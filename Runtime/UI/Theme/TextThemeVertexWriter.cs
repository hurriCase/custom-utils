using System;
using System.Collections.Generic;
using CustomUtils.Runtime.Attributes;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.UI.Theme.Materials;
using TMPro;
using UnityEngine;

namespace CustomUtils.Runtime.UI.Theme
{
    // TextMesh Pro builds its own mesh and skips mesh modifiers, so text gets its theme vertex data from here.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text), typeof(ThemeComponent))]
    internal sealed class TextThemeVertexWriter : MonoBehaviour
    {
        [SerializeField, Self] private TMP_Text _text;
        [SerializeField, Self] private ThemeComponent _themeComponent;

        private const float BackLayer = 1f;
        private const float FrontLayer = 2f;
        private const string UnderlayKeyword = "UNDERLAY_ON";

        private static readonly int _outlineWidthId = Shader.PropertyToID("_OutlineWidth");

        private readonly ThemeVertexWriter _vertexWriter = new();
        private readonly List<Vector4> _themeData = new();
        private readonly List<Vector4> _gradientSettings = new();

        private void OnEnable()
        {
            _text = _text.AsNullable() ?? GetComponent<TMP_Text>();
            _themeComponent = _themeComponent.AsNullable() ?? GetComponent<ThemeComponent>();

            _text.OnPreRenderText += WriteVertices;
            _text.SetAllDirty();
        }

        private void WriteVertices(TMP_TextInfo textInfo)
        {
            var rect = _text.rectTransform.rect;
            var gradientVertexData = _themeComponent.GetGradientVertexData();
            var gradientSettings = _vertexWriter.GetGradientSettings(gradientVertexData);

            for (var i = 0; i < textInfo.materialCount; i++)
            {
                ref var meshInfo = ref textInfo.meshInfo[i];
                if (!meshInfo.mesh)
                    continue;

                if (HasOutlineOrShadow(meshInfo.material))
                    SplitIntoLayers(ref meshInfo);

                _themeData.Clear();
                _gradientSettings.Clear();

                foreach (var position in meshInfo.vertices)
                {
                    var themeData = _vertexWriter.GetThemeData(position, rect, gradientVertexData);
                    _themeData.Add(themeData);
                    _gradientSettings.Add(gradientSettings);
                }

                // The extra channels must match the vertex count, which TMP only uploads after this callback.
                meshInfo.mesh.vertices = meshInfo.vertices;
                meshInfo.mesh.SetUVs(ThemeVertexWriter.ThemeDataChannel, _themeData);
                meshInfo.mesh.SetUVs(ThemeVertexWriter.GradientSettingsChannel, _gradientSettings);
            }

            _vertexWriter.EnableShaderChannels(_text);
        }

        private bool HasOutlineOrShadow(Material material) =>
            material && material.HasFloat(_outlineWidthId)
                     && (material.GetFloat(_outlineWidthId) > 0f || material.IsKeywordEnabled(UnderlayKeyword));

        // TMP draws each glyph's outline and shadow over the glyph before it. Figma keeps every outline and shadow under
        // every letter, so the quads are drawn twice: first all outlines and shadows, then all faces.
        private void SplitIntoLayers(ref TMP_MeshInfo meshInfo)
        {
            var vertexCount = meshInfo.vertexCount;
            if (vertexCount == 0)
                return;

            var layeredVertexCount = vertexCount * 2;
            if (meshInfo.vertices.Length < layeredVertexCount)
                meshInfo.ResizeMeshInfo(layeredVertexCount / 4);

            Array.Copy(meshInfo.vertices, 0, meshInfo.vertices, vertexCount, vertexCount);
            Array.Copy(meshInfo.uvs0, 0, meshInfo.uvs0, vertexCount, vertexCount);
            Array.Copy(meshInfo.uvs2, 0, meshInfo.uvs2, vertexCount, vertexCount);
            Array.Copy(meshInfo.colors32, 0, meshInfo.colors32, vertexCount, vertexCount);

            for (var i = 0; i < vertexCount; i++)
            {
                meshInfo.uvs0[i].z = BackLayer;
                meshInfo.uvs0[i + vertexCount].z = FrontLayer;
            }

            meshInfo.vertexCount = layeredVertexCount;
        }

        private void OnDisable()
        {
            _text.OnPreRenderText -= WriteVertices;
            _text.SetAllDirty();
        }
    }
}
