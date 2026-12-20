using System;
using UnityEngine;

namespace Tarot.Game
{
    // All coordinates are screen fractions. Use the initial deck size, then occupy the first N seats in deck order.
    public sealed class SelectionLayout
    {
        public Pose[] Cards { get; }
        public Pose[] Tray { get; }
        public int Rows { get; }

        public SelectionLayout(int count, int slots, float ratio, TableStyle style)
        {
            if (count < 1 || slots < 1 || ratio <= 0) throw new ArgumentOutOfRangeException();
            var board = style.selection;
            bool narrow = ratio < style.mobileRatio;
            Rect bounds = narrow ? board.portrait : board.landscape;
            float cellWidth = style.aspect + board.gutter;
            float cellHeight = 1 + board.gutter;
            int rows = 1;
            float best = 0;
            for (int r = 1; r <= count; r++)
            {
                int cols = (count + r - 1) / r;
                float size = Mathf.Min(ratio * bounds.width / (cols * cellWidth),
                                       bounds.height / (r * cellHeight + board.bend));
                if (size > best)
                {
                    best = size;
                    rows = r;
                }
            }
            Rows = rows;
            float h = Mathf.Min(board.maxHeight, best);
            int columns = (count + rows - 1) / rows;
            float dy = h * cellHeight, dx = h * cellWidth;
            // Keep the arc continuous across unequal rows. A half-cell offset must fit in the gap.
            float bend = Mathf.Min(board.bend, board.gutter * (columns - 1) * .4f);
            Cards = new Pose[count];
            int seat = 0;
            for (int r = 0; r < rows; r++)
            {
                // Short rows are centered and distributed evenly across the table.
                int length = Mathf.RoundToInt((r + 1f) * count / rows) - seat;
                for (int j = 0; j < length; j++)
                {
                    float column = j - (length - 1) * .5f;
                    float t = columns == 1 ? 0 : column * 2 / (columns - 1);
                    float x = bounds.center.x + column * dx / ratio;
                    float y = bounds.center.y + (r - (rows - 1) * .5f) * dy
                              + (t * t - .5f) * bend * h;
                    Cards[seat++] = new Pose(x, y, h, 0, board.pitch, 0, board.roll * t);
                }
            }
            Tray = new Pose[slots];
            float trayWidth = narrow ? board.trayWidth.y : board.trayWidth.x;
            float trayHeight = Mathf.Min(narrow ? board.trayHeight.y : board.trayHeight.x,
                                         trayWidth * ratio / (slots * cellWidth));
            for (int i = 0; i < slots; i++)
            {
                float x = .5f + (i - (slots - 1) * .5f) * trayHeight * cellWidth / ratio;
                Tray[i] = new Pose(x, narrow ? board.trayY.y : board.trayY.x, trayHeight, .035f);
            }
        }
    }
}
