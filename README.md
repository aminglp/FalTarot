# Fal Tarot

**A bilingual tarot game for Windows built with Unity 6, C# and an offline language model.**

[Download for Windows](https://github.com/aminglp/FalTarot/releases/latest) · [How local AI works](#how-local-ai-works) · [All 18 spreads](Delivery/Docs/RESEARCH.md) · [Portfolio](https://m.amingolparast-cv.workers.dev/#fal-tarot)

![The animated reading room with a crystal ball, a fortune teller and a choice of spreads](Media/Home.png)

Pick a spread, ask a question or leave it blank, then cut the deck and draw cards from the table. Change the order of the same three cards and a different card will describe the past, the present or the near future. Fal Tarot uses those positions to explain how the cards relate to your question.

- **78 illustrated cards and 18 spreads.** Try a single question, a relationship reading, the Celtic Cross or a twelve-month reading. Switch to the 22 Major Arcana or turn reversals off.
- **A three-dimensional table.** Cards settle into place, close the gap after each pick and turn over for the reveal. A glowing crystal ball and flickering candles light the illustrated room.
- **English and Persian.** Switch languages during play, browse the card library, save a reading locally or export it as plain text.
- **Two reading modes.** Generate a combined interpretation on the CPU or open the built-in instant reading at any time.

| Choose cards from the table | Read the combined result |
| --- | --- |
| ![Major Arcana selection](Media/MajorDraw.png) | ![An English reading with no question entered](Media/NoIntentEnglish.png) |

## Play on Windows

Get the files from the [latest release](https://github.com/aminglp/FalTarot/releases/latest). For the full offline experience, download **both** numbered archive parts into one folder. Open the `.001` file with 7-Zip and extract the whole game. Alternatively, join them in Windows Command Prompt, then extract the resulting ZIP in Explorer.

```bat
copy /b FalTarot-v5-Windows.zip.001+FalTarot-v5-Windows.zip.002 FalTarot-v5-Windows.zip
```

Run **FalTarot.exe** from the extracted folder. Leave its companion files in place. The full build already contains the model. No API key, AI account, local web server or dedicated GPU is needed for inference.

The smaller **Instant** ZIP includes the same game and the built-in reading engine. To enable generative readings in that copy, put the [pinned GGUF file](https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/Qwen3.5-4B-Q4_K_M.gguf) under `LocalAI` beside the executable and restart.

## How local AI works

| Component | Implementation |
| --- | --- |
| Language model | [Qwen3.5-4B](https://huggingface.co/Qwen/Qwen3.5-4B) with [Unsloth's Q4_K_M GGUF](https://huggingface.co/unsloth/Qwen3.5-4B-GGUF) |
| Model file | `Qwen3.5-4B-Q4_K_M.gguf` · 2,740,937,888 bytes |
| Inference | [llama.cpp](https://github.com/ggml-org/llama.cpp/releases/tag/b13373) on the Windows CPU, seven model threads by default |
| Integration | Unity C# launches a short-lived local process and passes the prompt through a local Windows named pipe |
| Output | One sentence per position, a two-sentence summary and a single next step |

### From a draw to a reading

1. **Unity fixes the draw.** [DrawPile](Assets/Tarot/Runtime/Core/Deck/DrawPile.cs) and the reading session own the shuffle, cut and selection without replacement. The model has no control over card choice, orientation or order.
2. **The game builds the context.** [ReadingPrompt](Assets/Tarot/Runtime/LocalAI/ReadingPrompt.cs) provides the question, spread name and each card's position, name, direction, theme and short meaning. Reversed cards use their own authored meanings. A separate instruction handles an empty question with an everyday example.
3. **The model connects the positions.** For example, in a three-card reading about sharing a booth, the Moon in the past can suggest missing information about costs. Strength in the present can point to negotiating responsibilities. The Sun in the final position can suggest what progress would look like. A useful next step might be to agree on the rent split before booking. This is an illustration of the intended behavior, not a fixed answer.
4. **The runtime shapes and checks the result.** [ResponseFormat](Assets/Tarot/Runtime/LocalAI/ResponseFormat.cs) constructs a grammar for the exact number of positions. [Completion](Assets/Tarot/Runtime/LocalAI/Completion.cs) applies repetition penalties. [Synthesis](Assets/Tarot/Runtime/Core/Interpretation/Synthesis.cs) checks the language, missing or repeated rows and repeated phrases.
5. **The player stays in control.** [LocalReader](Assets/Tarot/Runtime/LocalAI/LocalReader.cs) can retry an invalid response once with shorter instructions and a different seed. Both attempts share a 145-second deadline. **Use instant reading** cancels generation. A missing model, timeout or unusable response leaves the built-in interpretation available.

The instant path uses authored card data, spread positions and a small local intent classifier. The AI path adds a combined explanation across the spread. Neither path sends a question to a remote inference service.

### Privacy and limits

The prompt travels to the child process in memory. Saving and exporting are optional. The journal and text exports are **unencrypted** in `%USERPROFILE%\AppData\LocalLow\FalTarot\Fal Tarot`. An exported file remains separate from the journal.

On one Intel Core i7-12700K test machine, eight end-to-end scenarios took approximately 15–43 seconds each for inference. Hardware, the spread and retries affect latency. A well-formed answer can still be vague or inconsistent, especially in longer Persian readings. Use the game for reflection and entertainment. It cannot predict an outcome or establish facts about someone else.

## Build from source

1. Open the repository in **Unity 6000.3.2f1** with Windows Build Support and the Universal Render Pipeline. The first editor setup may need network access for Unity packages.
2. Get the GGUF from a complete Windows release or from the [pinned model revision](https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/Qwen3.5-4B-Q4_K_M.gguf). The model weights are excluded from Git. In PowerShell, run the following command from the repository root with your local file path.

   ```powershell
   .\Delivery\Tools\ImportModel.ps1 -Source 'D:\Games\FalTarot\LocalAI\Qwen3.5-4B-Q4_K_M.gguf'
   ```

   The importer verifies SHA-256 before and after copying to `Delivery/LocalAI`. If the file is already there, run the script without arguments to check it. Expected SHA-256 is `00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4`.
3. Open [ReadingRoom.unity](Assets/Tarot/Scenes/ReadingRoom.unity) and press Play. Without a model, the editor can still show the instant reading.
4. Choose **Tarot → Build Windows** to create `Delivery/Windows-v5/FalTarot.exe` with the local runtime and model. The full build requires the model file.
5. Run **Test Runner → EditMode → Tarot.Tests**. Edition 5 passed 68 EditMode tests. The separate `GameBuild.ValidationBuild` player exercises the game with synthetic questions, including position swaps, empty questions, cancellation, saving and a twelve-card spread.

## Project guide

| Area | Start here |
| --- | --- |
| Card data and spread definitions | [TarotSettings](Assets/Tarot/Data/TarotSettings.asset), [Cards](Assets/Tarot/Data/Cards), [Spreads](Assets/Tarot/Data/Spreads) |
| Question handling, draw rules and instant readings | [Core](Assets/Tarot/Runtime/Core) |
| Session orchestration, cancellation and saved results | [ReadingFlow](Assets/Tarot/Runtime/Application/ReadingFlow.cs) |
| Bilingual model prompts, sampling settings and token limits | [Synthesis.json](Assets/Tarot/Data/Synthesis.json) |
| Table, animation and user interface | [Table](Assets/Tarot/Runtime/Table), [Motion](Assets/Tarot/Runtime/Motion), [UI](Assets/Tarot/Runtime/UI) |
| Tests and build tools | [Tests](Assets/Tarot/Tests), [GameBuild](Assets/Tarot/Editor/GameBuild.cs) |

The Unity assets are the runtime source of truth. Preserve card IDs and position order when changing content so previously saved readings keep their meaning.

## Credits

See [deck research and artwork provenance](Delivery/Docs/RESEARCH.md), the [78-file artwork manifest](Delivery/Docs/artwork.json), [font and RTLTMPro notices](Delivery/Docs) and [model and runtime licenses](Delivery/LocalAI).
