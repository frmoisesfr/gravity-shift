using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using GravityShift.Core;

namespace GravityShift.EditorTools
{
    /// <summary>Menú Gravity Shift: comprobar niveles y convertir el texto de campaña en prefabs.</summary>
    public static class LevelTools
    {
        public const string Root = "Assets/GravityShift/";
        const string LevelFolder = Root + "Prefabs/Levels/";

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root + path);

        [MenuItem("Gravity Shift/Comprobar que todos los niveles tienen solución")]
        public static void ValidateAll() => Debug.Log(Validate(out _));

        public static string Validate(out int failures)
        {
            failures = 0;
            var report = new StringBuilder("Niveles de campaña:\n");
            var catalog = Load<LevelCatalog>("Settings/Catalogo.asset");
            int n = 0;
            foreach (LevelCatalog.World world in catalog.worlds)
                foreach (Level prefab in world.levels)
                {
                    n++;
                    Level copy = Object.Instantiate(prefab);
                    copy.Collect();
                    SolverResult r = LevelSolver.Solve(copy.ToSpec(), copy.energy);
                    Object.DestroyImmediate(copy.gameObject);
                    if (!r.Solved) failures++;
                    report.AppendLine(r.Solved
                        ? $"  {n,2}. {prefab.title}: se resuelve con {r.Flips} cambios (energía {prefab.energy}, estrella {prefab.parFlips})"
                        : $"  {n,2}. {prefab.title}: SIN SOLUCIÓN con energía {prefab.energy}");
                }
            return report.ToString();
        }

        [MenuItem("Gravity Shift/Regenerar prefabs de nivel desde el texto…")]
        static void RebuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Regenerar niveles",
                "Se reescribirán los 24 prefabs de Prefabs/Levels a partir de Levels/campaign.txt. " +
                "Se perderán los cambios hechos a mano en esos prefabs.", "Regenerar", "Cancelar"))
                BakeCampaign();
        }

        public static void BakeCampaign()
        {
            var text = Load<TextAsset>("Levels/campaign.txt");
            var kit = Load<LevelKit>("Settings/KitDePiezas.asset");
            var catalog = Load<LevelCatalog>("Settings/Catalogo.asset");
            List<LevelSpec> specs = LevelText.ParseAll(text.text);
            int per = Mathf.CeilToInt(specs.Count / (float)catalog.worlds.Length);
            for (int w = 0; w < catalog.worlds.Length; w++)
            {
                LevelCatalog.World world = catalog.worlds[w];
                string folder = $"{LevelFolder}Mundo {w + 1}";
                Directory.CreateDirectory(folder);
                AssetDatabase.ImportAsset(folder);
                var levels = new List<Level>();
                for (int i = 0; i < per && w * per + i < specs.Count; i++)
                {
                    LevelSpec spec = specs[w * per + i];
                    Level level = kit.Build(spec, world.theme, null, (prefab, parent) => (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent));
                    string path = $"{folder}/Nivel {w + 1}-{i + 1}.prefab";
                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(level.gameObject, path);
                    Object.DestroyImmediate(level.gameObject);
                    levels.Add(saved.GetComponent<Level>());
                }
                world.levels = levels.ToArray();
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Tiempo mínimo posible de cada nivel, tal como está en los prefabs.</summary>
        public static int[] FastestTimes()
        {
            var list = new List<int>();
            foreach (LevelCatalog.World world in Load<LevelCatalog>("Settings/Catalogo.asset").worlds)
                foreach (Level prefab in world.levels)
                {
                    Level copy = Object.Instantiate(prefab);
                    copy.Collect();
                    list.Add(RunRules.FastestMs(copy.ToSpec()));
                    Object.DestroyImmediate(copy.gameObject);
                }
            return list.ToArray();
        }

        /// <summary>Hay que usarlo, y volver a subir el servidor, después de cambiar niveles de la campaña.</summary>
        [MenuItem("Gravity Shift/Actualizar límites del ranking")]
        public static void UpdateLimits()
        {
            string path = Root + "Scripts/Core/CampaignLimits.cs", text = File.ReadAllText(path);
            int from = text.LastIndexOf('{', text.LastIndexOf("};")), to = text.LastIndexOf("};");
            File.WriteAllText(path, text.Substring(0, from) + "{ " + string.Join(", ", FastestTimes()) + " " + text.Substring(to));
            AssetDatabase.ImportAsset(path);
        }

        [MenuItem("Gravity Shift/Borrar progreso guardado")]
        static void ErasePrefs() { Progress.Erase(); Debug.Log("Progreso borrado."); }
    }
}
