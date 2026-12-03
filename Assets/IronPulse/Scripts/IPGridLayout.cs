using UnityEngine;

namespace IronPulse
{
    // Rows run south to north. Digits are terraces, arrows rise one tier and H is a tower.
    // A is a north-facing ramp from tier one to tier two.
    public sealed class IPGridLayout
    {
        public const int Width = 8, CellCount = Width * Width;
        public const float CellSize = 5f, Rise = 2.5f;
        public const int EntryCell = 11;
        public static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };

        public static readonly IPGridLayout[] All =
        {
            new IPGridLayout("Перекрёсток", "Две открытые оси между четырьмя башнями.",
                "20E2EF", "FF4D25",
                "00000000", "0^0000^0", "01H00H10", "00000000",
                "00000000", "01H00H10", "0v0000v0", "00000000"),
            new IPGridLayout("Каскад", "Три террасы с обзором на нижнюю площадку.",
                "FFB547", "65DFFF",
                "00000000", "00H00H00", "0^00^^00", "11111111",
                "1A11AA11", "22222222", "22H22H22", "22222222"),
            new IPGridLayout("Разлом", "Два боковых гребня над узким коридором.",
                "BC8AFF", "60F4DD",
                "00000000", "0^^00^^0", "11100111", "1H1001H1",
                "11<00>11", "1H1001H1", "1vv00vv1", "00000000"),
            new IPGridLayout("Кольцо", "Верхняя петля вокруг центрального монолита.",
                "ACF75F", "FF845A",
                "11111111", "11v00v11", "1<0000>1", "100HH001",
                "100HH001", "1<0000>1", "11^00^11", "11111111")
        };

        public readonly string Name, Description;
        public readonly Color Accent, Signal;
        readonly string[] rows;

        IPGridLayout(string name, string description, string accent, string signal, params string[] rows)
        {
            Name = name;
            Description = description;
            ColorUtility.TryParseHtmlString("#" + accent, out Accent);
            ColorUtility.TryParseHtmlString("#" + signal, out Signal);
            this.rows = rows;
        }

        public char Tile(int cell) => rows[cell / Width][cell % Width];
        public bool Walkable(int cell) => cell >= 0 && Tile(cell) != 'H';
        public bool IsPad(int cell)
        {
            int x = cell % Width, z = cell / Width;
            return (x == 0 || x == Width - 1) && (z == 1 || z == 4 || z == 6)
                || (z == 0 || z == Width - 1) && (x == 2 || x == 5);
        }

        public float Height(int cell, float u, float v)
        {
            switch (Tile(cell))
            {
                case '^': return Rise * v;
                case 'v': return Rise * (1f - v);
                case '>': return Rise * u;
                case '<': return Rise * (1f - u);
                case 'A': return Rise * (1f + v);
                case 'H': return Rise * 3.4f;
                default: return Rise * (Tile(cell) - '0');
            }
        }

        public Vector3 Point(int cell, float u = .5f, float v = .5f) =>
            new Vector3((cell % Width + u - Width * .5f) * CellSize, Height(cell, u, v),
                        (cell / Width + v - Width * .5f) * CellSize);

        public static int CellAt(Vector3 position)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(position.x / CellSize + Width * .5f), 0, Width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(position.z / CellSize + Width * .5f), 0, Width - 1);
            return z * Width + x;
        }

        public static int Neighbor(int cell, Vector2Int delta)
        {
            int x = cell % Width + delta.x, z = cell / Width + delta.y;
            return x < 0 || x >= Width || z < 0 || z >= Width ? -1 : z * Width + x;
        }

        public bool CanCross(int from, int to, Vector2Int direction)
        {
            if (!Walkable(from) || !Walkable(to)) return false;
            var u = .5f + .5f * direction.x;
            var v = .5f + .5f * direction.y;
            return Mathf.Abs(Height(from, u, v) - Height(to, 1f - u, 1f - v)) < .4f;
        }
    }
}
