using System;
using System.Collections.Generic;
using System.Linq;
using Tarot.Core;
using System.Threading;
using System.Threading.Tasks;

namespace Tarot.Game
{
    public enum Page
    {
        Table,
        Spreads,
        Intent,
        Guide,
        Report,
        History,
        ConfirmDelete,
        Leave,
        Library,
        Card
    }
    public sealed class ReadingFlow
    {
        public readonly Catalog Data;
        public readonly ReadingSession Session;
        public readonly Language L;
        public readonly GameRules Rules;
        public readonly IJournal Journal;
        public readonly TableSound Sound;
        readonly IInterpreter interpreter;
        readonly IReadingSynthesizer synthesizer;
        CancellationTokenSource cancellation;
        Task<Synthesis> job;
        public bool Pending => job != null;
        public bool Synthesized { get; private set; }
        public bool Unavailable { get; private set; }
        readonly SoundPalette sounds;
        readonly Action<bool> remember;
        public Page Current { get; private set; }
        public string Question = "", Query = "", Notice = "";
        public bool Majors, Reversals;
        public int LibraryPage, CardId, ScrollTo = -1;
        public Reading Opened { get; private set; }
        public Report Report { get; private set; }
        public bool FromHistory { get; private set; }
        public bool ShowDetails { get; private set; }
        public void ToggleDetails()
        {
            ShowDetails = !ShowDetails;
            ScrollTo = -1;
            Refresh();
        }
        public event Action<bool, bool> Changed;
        public ReadingFlow(Catalog data, ReadingSession session, Language language, TarotSettings config,
                           IJournal journal, IInterpreter interpreter, TableSound sound,
                           Action<bool> remember, IReadingSynthesizer synthesizer = null)
        {
            Data = data;
            Session = session;
            L = language;
            Rules = config.rules;
            Journal = journal;
            this.interpreter = interpreter;
            this.synthesizer = synthesizer;
            Sound = sound;
            sounds = config.audio;
            this.remember = remember;
            Majors = Rules.onlyMajors;
            Reversals = Rules.allowReversals;
        }
        void Refresh(bool instant = true, bool shuffle = false) => Changed?.Invoke(instant, shuffle);
        public void Open(Page p)
        {
            Notice = "";
            if (p != Page.Report) Cancel();
            Current = p;
            ScrollTo = -1;
            Refresh();
        }
        public void Back()
        {
            if (Current == Page.Card)
                Open(Page.Library);
            else if (Current == Page.ConfirmDelete || Current == Page.Report && FromHistory)
                Open(Page.History);
            else if (Current == Page.Table && Session.Phase != Phase.Home)
                Open(Page.Leave);
            else
                Open(Page.Table);
        }
        public void ChangeLanguage()
        {
            L.Persian = !L.Persian;
            remember(L.Persian);
            if (Current == Page.Report) PrepareAnswer();
            Notice = "";
            Refresh();
        }
        public void Select(string id)
        {
            Session.Select(id);
            Open(Page.Table);
        }
        public void Cycle(int delta)
        {
            var ids = Data.Spreads.Select(x => x.id).ToList();
            Select(ids[(ids.IndexOf(Session.Layout.id) + delta + ids.Count) % ids.Count]);
        }
        public void ToggleMajor()
        {
            Majors = !Majors;
            Refresh();
        }
        public void ToggleReverse()
        {
            Reversals = !Reversals;
            Refresh();
        }
        public void ToggleSound()
        {
            Sound.Toggle();
            Sound.Play(sounds.tap);
            Refresh();
        }
        public void Begin()
        {
            Session.Begin(Question, Majors, Reversals);
            Current = Page.Table;
            Sound.Play(sounds.shuffle);
            Refresh(false, true);
        }
        public void Reshuffle()
        {
            Session.Shuffle();
            Sound.Play(sounds.shuffle);
            Refresh(false, true);
        }
        public void Press(int index)
        {
            if (Current != Page.Table) return;
            switch (Session.Phase)
            {
            case Phase.Home:
                Open(Page.Intent);
                return;
            case Phase.Cut:
                Session.Cut(index);
                Sound.Play(sounds.shuffle);
                break;
            case Phase.Pick:
                Session.Draw(index);
                Sound.Play(sounds.deal);
                break;
            case Phase.Reveal:
                if (index == Session.Revealed) Reveal(false);
                return;
            case Phase.Complete:
                Read(Session.Result, false, index);
                return;
            }
            Refresh(false);
        }
        public void DrawAll()
        {
            Session.Fill();
            Sound.Play(sounds.deal);
            Refresh(false);
        }
        public void Reveal(bool all)
        {
            Session.Reveal(all);
            Sound.Play(sounds.reveal);
            Refresh(false);
        }
        public void Read(Reading reading, bool history = false, int index = -1)
        {
            FromHistory = history;
            Opened = reading;
            ScrollTo = index;
            ShowDetails = index >= 0;
            PrepareAnswer();
            Notice = "";
            Current = Page.Report;
            Refresh();
        }
        void PrepareAnswer()
        {
            Cancel();
            Report = interpreter.Read(Opened, L);
            Unavailable = false;
            Synthesized = false;
            var saved = L.Persian ? Opened.persianAnswer : Opened.englishAnswer;
            if (saved != null && saved.Usable(L.Persian, Opened.picks.Length))
                Apply(saved);
            else if (synthesizer != null)
            {
                cancellation = new CancellationTokenSource();
                job = synthesizer.Generate(Opened, L.Persian, cancellation.Token);
            }
        }
        void Apply(Synthesis answer)
        {
            Synthesized = true;
            Report.Answer = answer.answer;
            Report.Next = answer.step;
            for (int i = 0; i < Report.Rows.Count; i++)
            {
                var row = Report.Rows[i];
                row.Body = answer.links[i];
                row.Question = row.Prompt = "";
            }
        }
        public void Poll()
        {
            if (job == null || !job.IsCompleted) return;
            var completed = job;
            job = null;
            cancellation.Dispose();
            cancellation = null;
            Synthesis answer = completed.Status == TaskStatus.RanToCompletion ? completed.Result : null;
            if (completed.IsFaulted) _ = completed.Exception;
            if (answer != null && answer.Usable(L.Persian, Opened.picks.Length))
            {
                if (L.Persian) Opened.persianAnswer = answer;
                else Opened.englishAnswer = answer;
                Apply(answer);
            }
            else Unavailable = true;
            Refresh();
        }
        public void Cancel()
        {
            if (job == null) return;
            var previous = job;
            job = null;
            cancellation.Cancel();
            cancellation.Dispose();
            cancellation = null;
            _ = previous.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        }
        public void Quick()
        {
            Cancel();
            Refresh();
        }
        public void Retry()
        {
            PrepareAnswer();
            Refresh();
        }
        public void Reset()
        {
            Cancel();
            Session.Reset();
            Opened = null;
            Report = null;
            Question = "";
            Notice = "";
            Current = Page.Table;
            Refresh(false);
        }
        public void Save()
        {
            var status = Journal.Save(Opened);
            Notice = L[status == WriteStatus.Saved       ? "saved"
                       : status == WriteStatus.Full      ? "fullBook"
                       : status == WriteStatus.Duplicate ? "already"
                                                         : "saveError"];
            ScrollTo = -1;
            Refresh();
        }
        public void Export()
        {
            string path = Journal.Export(L.Of(Data.Spread(Opened.spread).name) + "\n" + Opened.date + "\n" +
                                         Opened.question + "\n" + Report.ToText() + "\n" + L["caution"]);
            Notice = path == null ? L["saveError"] : L["exported"] + "\n" + path;
            ScrollTo = -1;
            Refresh();
        }
        public void Confirm(Reading reading)
        {
            Opened = reading;
            Open(Page.ConfirmDelete);
        }
        public void Remove()
        {
            if (Journal.Remove(Opened.key))
                Open(Page.History);
            else
            {
                Notice = L["saveError"];
                Refresh();
            }
        }
        public void Search()
        {
            LibraryPage = 0;
            Open(Page.Library);
        }
        public void Browse(int delta)
        {
            LibraryPage += delta;
            Open(Page.Library);
        }
        public void Inspect(int id)
        {
            CardId = id;
            Open(Page.Card);
        }
    }
}
