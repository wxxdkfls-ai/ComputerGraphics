using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace MuseumOfLies.Editor
{
    // URP removes every ForwardLit variant for this project on Android.
    // Suspend its unused-variant rule for that pass, then restore it for subsequent shaders.
    internal sealed class QuestLitShaderBuild : IPreprocessShaders
    {
        private static FieldInfo stripUnusedVariants;
        private static bool? previousValue;

        public int callbackOrder => -100;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (!BuildPipeline.isBuildingPlayer || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
                shader.name != "Universal Render Pipeline/Lit" || snippet.passName != "ForwardLit" || variants.Count == 0)
                return;

            stripUnusedVariants ??= AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Rendering.Universal.ShaderBuildPreprocessor"))
                .OfType<Type>()
                .FirstOrDefault()
                ?.GetField("s_StripUnusedVariants", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            if (stripUnusedVariants?.GetValue(null) is not bool enabled || !enabled)
                return;

            previousValue = enabled;
            stripUnusedVariants.SetValue(null, false);
        }

        internal static void Restore()
        {
            if (!previousValue.HasValue)
                return;

            stripUnusedVariants.SetValue(null, previousValue.Value);
            previousValue = null;
        }
    }

    internal sealed class RestoreQuestLitShaderStripping : IPreprocessShaders
    {
        public int callbackOrder => 100;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            QuestLitShaderBuild.Restore();
        }
    }
}
