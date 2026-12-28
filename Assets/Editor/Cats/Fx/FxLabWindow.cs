using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.Cats.EditorTools
{
    /// <summary>Cats / Лаборатория эффектов. В режиме игры показывает любой эффект в 2,4 м перед главной камерой, по очереди или все сразу для замера.</summary>
    public class FxLabWindow : EditorWindow
    {
        Vector2 scroll; int stage = 1, loop, index = -1; float next, distance = 2.4f, size = 1f; bool parade, mirror; FxStress stress; string shown = "";
        [MenuItem("Cats/Лаборатория эффектов")] static void Open() { GetWindow<FxLabWindow>("Эффекты"); }
        void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Нажми Play: эффекты показываются в игре.", MessageType.Info); parade = false; loop = 0; return; }
            MischiefFx.Warm();
            MischiefFx.Tier = EditorGUILayout.IntSlider("Уровень (0 Низкая, 2 Высокая)", MischiefFx.Tier, 0, 2); MischiefFx.Dim = EditorGUILayout.Slider("Свет (0,8 без пробок)", MischiefFx.Dim, 0.6f, 1f);
            distance = EditorGUILayout.Slider("Расстояние, м", distance, 0.6f, 8f); size = EditorGUILayout.Slider("Размер", size, 0.5f, 2f); mirror = EditorGUILayout.Toggle("Зеркально", mirror); stage = EditorGUILayout.IntSlider("Этап", stage, 1, 5);
            EditorGUILayout.LabelField("Наклеек сейчас: " + MischiefFx.QuadsNow + (stress != null ? ", больше всего: " + stress.Peak : "") + "   " + shown);
            if (GUILayout.Button(parade ? "Остановить показ" : "Показать по очереди")) { parade = !parade; index = -1; next = 0f; }
            if (GUILayout.Button(stress != null ? "Убрать нагрузку" : "Самый тяжёлый момент")) { if (stress != null) Destroy(stress.gameObject); else stress = new GameObject("FxStress").AddComponent<FxStress>(); }
            if (GUILayout.Button("Убрать всё")) { parade = false; loop = 0; MischiefFx.StopAll(); }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var e in MischiefFx.All) if (e.stage == stage && GUILayout.Button(e.id + ":  " + e.job, EditorStyles.miniButtonLeft)) Show(e);
            EditorGUILayout.EndScrollView();
        }
        void Show(FxEffect e)
        {
            MischiefFx.Stop(loop); loop = 0; var c = Camera.main; if (c == null) { shown = "нет главной камеры"; return; } shown = e.id;
            int h = MischiefFx.PlayAt(e.id, c.transform.TransformPoint(new Vector3(0f, -0.2f, distance)), new Color(0.45f, 0.24f, 0.27f), null, mirror, size); if (e.loop != 0) loop = h;
        }
        void Update()
        {
            if (!Application.isPlaying) return; Repaint(); if (!parade || Time.time < next) return;
            var list = new List<FxEffect>(); foreach (var e in MischiefFx.All) if (e.stage == stage) list.Add(e);
            if (list.Count == 0 || ++index >= list.Count) { parade = false; MischiefFx.Stop(loop); loop = 0; return; }
            Show(list[index]); next = Time.time + Mathf.Max(1.2f, list[index].len) + 0.3f;
        }
    }
}
