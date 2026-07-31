using System;
using UnityEditor;
using UnityEngine;

namespace Crownfall.Editor
{
    public static class TinySwordsBatch
    {
        public static void InstallAndValidate()
        {
            int exitCode = 1;
            try
            {
                TinySwordsInstallResult result = TinySwordsInstaller.Install();
                TinySwordsValidationReport validation = TinySwordsInstaller.ValidateInstallation();
                if (result.Succeeded && validation.IsValid)
                {
                    Debug.Log(
                        $"Crownfall Tiny Swords batch succeeded. {result.Report}\n{validation}");
                    exitCode = 0;
                }
                else
                {
                    Debug.LogError(
                        $"Crownfall Tiny Swords batch failed. {result.Report}\n{validation}");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
