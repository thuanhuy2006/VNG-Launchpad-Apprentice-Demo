using System.Linq;
using MazeOut.Core;
using UnityEngine;

namespace MazeOut.Game
{
    /// <summary>Faint dots on every cell of the board, so players can line up where an arrow will go.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GridDots : MonoBehaviour
    {
        const int Sides = 16;

        [SerializeField] Color color = new Color32(0xCB, 0xD5, 0xE8, 0xFF);
        [SerializeField, Range(0.02f, 0.4f), Tooltip("Dot diameter, in cells. Keep it thinner than the arrows.")] float size = 0.12f;

        Mesh _mesh;
        BoardShape _shape;

        public float Size => size;
        public Color Color => color;

        public void Build(BoardShape shape)
        {
            _shape = shape;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Grid Dots" };
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            var cells = shape.Cells().ToArray();
            var vertices = new Vector3[cells.Length * Sides];
            var colors = new Color[vertices.Length];
            var triangles = new int[cells.Length * (Sides - 2) * 3];
            // Unlike line renderers, meshes do not convert their vertex colours to linear space.
            var vertexColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            int t = 0;
            for (int dot = 0; dot < cells.Length; dot++)
            {
                var center = new Vector3(cells[dot].X, cells[dot].Y);
                int first = dot * Sides;
                for (int i = 0; i < Sides; i++)
                {
                    float angle = -2f * Mathf.PI * i / Sides;
                    vertices[first + i] = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (size * 0.5f);
                    colors[first + i] = vertexColor;
                }
                for (int i = 2; i < Sides; i++)
                {
                    triangles[t++] = first;
                    triangles[t++] = first + i - 1;
                    triangles[t++] = first + i;
                }
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.colors = colors;
            _mesh.triangles = triangles;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

#if UNITY_EDITOR
        // Lets colour and size be tuned while the game is running.
        void OnValidate()
        {
            if (_mesh != null) Build(_shape);
        }
#endif
    }
}
