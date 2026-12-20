using System.Linq;
using NUnit.Framework;
using Tarot.Game;
using UnityEditor;
using UnityEngine;

namespace Tarot.Tests
{
    public sealed class SelectionLayoutTests
    {
        [TestCase(1920,1080)]
        [TestCase(1440,900)]
        [TestCase(1024,768)]
        [TestCase(3440,1440)]
        [TestCase(495,880)]
        [TestCase(720,800)]
        [TestCase(900,900)]
        public void BothDecksAreFullyVisible(int width, int height)
        {
            var style = AssetDatabase.LoadAssetAtPath<TableStyle>("Assets/Tarot/Data/Style.asset");
            float ratio = (float)width / height;
            foreach (int count in new[] { 22, 78 })
            {
                var layout = new SelectionLayout(count, 12, ratio, style);
                Assert.AreEqual(count, layout.Cards.Length);
                Assert.AreEqual(12, layout.Tray.Length);
                var boxes = layout.Cards.Concat(layout.Tray).Select(p => {
                    float sn = Mathf.Abs(Mathf.Sin(p.roll * Mathf.Deg2Rad));
                    float cs = Mathf.Abs(Mathf.Cos(p.roll * Mathf.Deg2Rad));
                    var size = new Vector2((cs * style.aspect + sn) / ratio, cs + sn * style.aspect) * p.size;
                    return new Rect(p.center - size / 2, size);
                }).ToArray();
                for (int i = 0; i < boxes.Length; i++)
                {
                    Assert.That(boxes[i].xMin, Is.GreaterThan(0));
                    Assert.That(boxes[i].yMin, Is.GreaterThan(0));
                    Assert.That(boxes[i].xMax, Is.LessThan(1));
                    Assert.That(boxes[i].yMax, Is.LessThan(1));
                    for (int other = i + 1; other < boxes.Length; other++)
                        if (boxes[i].Overlaps(boxes[other]))
                            Assert.Fail("Overlapping seats " + i + " and " + other);
                }
            }
        }
    }
}
