using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Clasificación semanal, récords históricos y campeones: una tabla global y otra por nivel, con el puesto propio siempre a la vista.</summary>
    public class RankingScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] Button close, previous, next, rename;
        [SerializeField] TMP_Text board, myRank, myName, myScore, myLeague, status, reset, renameLabel;
        [SerializeField] ScrollRect scroll; [SerializeField] RankingRow rowPrefab;
        [Header("Vistas: semana, récords y campeones")] [SerializeField] Button[] tabs; [SerializeField] TMP_Text[] tabLabels; [SerializeField] Image[] tabFills;
        [Header("Apodo")] [SerializeField] GameObject dialog; [SerializeField] TMP_InputField input; [SerializeField] TMP_Text problem; [SerializeField] Button save, cancel;

        readonly List<RankingRow> rows = new(); int level = -1, request; float clock; RankView view;
        public static readonly Color Gold = new(1f, .82f, .35f), Silver = new(.80f, .88f, .96f), Bronze = new(.93f, .60f, .38f);
        public static Color LeagueColor(string id) => id == "oro" ? Gold : id == "plata" ? Silver : Bronze;
        public static string LeagueName(string id) => id == "oro" ? "LIGA DE ORO" : id == "plata" ? "LIGA DE PLATA" : "LIGA DE BRONCE";

        /// <summary>Tabla que se abrirá la próxima vez: -1 es la global.</summary>
        public static int OpenAt = -1;

        void Awake()
        {
            close.onClick.AddListener(() => ui.CloseOverlay()); previous.onClick.AddListener(() => Step(-1)); next.onClick.AddListener(() => Step(1));
            for (int i = 0; i < tabs.Length; i++) { var v = (RankView)i; tabs[i].onClick.AddListener(() => { view = v; clock = 0f; Refresh(); }); }
            rename.onClick.AddListener(OpenDialog); cancel.onClick.AddListener(() => dialog.SetActive(false)); save.onClick.AddListener(Save);
            input.characterLimit = Nickname.Max; input.onValueChanged.AddListener(_ => problem.text = ""); input.onSubmit.AddListener(_ => Save()); input.GetComponent<WebTextField>().Submitted += Save;
        }

        protected override void OnShow() { level = Mathf.Clamp(OpenAt, -1, LevelManager.Instance.Catalog.Count - 1); OpenAt = -1; view = RankView.Week; dialog.SetActive(false); clock = 0f; Refresh(); }
        protected override void OnHide() => request++;

        void Update() { clock -= Time.unscaledDeltaTime; if (clock > 0f) return; clock = 20f; if (view != RankView.Week) { reset.text = view == RankView.Records ? "Récords históricos: no se reinician" : "Cada lunes, una nueva corona"; return; }
            var t = RankingService.UntilReset(DateTime.UtcNow); reset.text = "Nueva temporada en " + (t.Days > 0 ? $"{t.Days} d {t.Hours} h" : $"{t.Hours} h {t.Minutes} min"); }

        void Step(int d) { int n = LevelManager.Instance.Catalog.Count + 1; level = (level + 1 + d + n) % n - 1; Refresh(); }

        async void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++) { bool on = i == (int)view; tabLabels[i].color = on ? Gold : new Color(.62f, .74f, .86f); tabFills[i].color = on ? new Color(.22f, .80f, .95f, .22f) : new Color(1f, 1f, 1f, .045f); }
            int id = ++request; board.text = level < 0 ? "GLOBAL" : $"{level + 1} · {LevelManager.Instance.Catalog.levels[level].title.ToUpperInvariant()}"; renameLabel.text = RankingService.HasName ? "CAMBIAR APODO" : "ELEGIR APODO";
            foreach (var r in rows) r.gameObject.SetActive(false); Mine(null); status.text = "Escuchando la red…";
            try
            {
                var page = await RankingService.Load(level, view); if (id != request || !this) return;
                status.text = page.rows.Count > 0 ? "" : view == RankView.Week ? "Nadie ha puntuado esta semana.\n¡Estrena la tabla!" : view == RankView.Records ? "Aún no hay récords.\n¡Pon el primero!" : "Aún no hay campeones.\nEl primero se corona el lunes."; if (view == RankView.Champions) Crowns(page.rows); else Mine(page.me); scroll.verticalNormalizedPosition = 1f;
                for (int i = 0; i < page.rows.Count; i++) { if (i == rows.Count) rows.Add(Instantiate(rowPrefab, scroll.content)); rows[i].gameObject.SetActive(true); rows[i].Set(page.rows[i], view == RankView.Champions); }
            }
            catch (Exception e) { if (id != request || !this) return; Debug.Log("Clasificación no disponible: " + e.Message); status.text = "Sin conexión con la clasificación.\nPuedes seguir jugando."; }
        }

        void Mine(RankRow? me)
        {
            myName.text = me?.name ?? (RankingService.HasName ? RankingService.Name : "Tu puesto"); myRank.text = me.HasValue ? me.Value.rank + "º" : "–"; myScore.text = me.HasValue ? RankingRow.Number(me.Value.score) : "";
            myLeague.text = me.HasValue ? LeagueName(me.Value.league) : "Aún sin puntuar"; myLeague.color = me.HasValue ? LeagueColor(me.Value.league) : new Color(.62f, .74f, .86f);
        }

        void Crowns(List<RankRow> all)
        {
            int n = 0; foreach (var r in all) if (r.mine) n++; Mine(null); if (n == 0) { myLeague.text = "Aún sin coronas"; return; }
            myRank.text = n.ToString(); myLeague.text = n == 1 ? "CORONA DE CAMPEÓN" : "CORONAS DE CAMPEÓN"; myLeague.color = Gold;
        }

        // ------------------------------------------------------------------ apodo
        void OpenDialog() { dialog.SetActive(true); input.text = RankingService.Name; problem.text = ""; save.interactable = true; input.GetComponent<WebTextField>().Open(); }

        async void Save()
        {
            if (!dialog.activeSelf || !save.interactable) return;
            string name = input.text.Trim(); string bad = Nickname.Problem(name); if (bad != null) { problem.text = bad; return; }
            save.interactable = false; problem.text = "Guardando…";
            try { await RankingService.Rename(name); if (!this) return; dialog.SetActive(false); Refresh(); }
            catch (Exception e) { if (!this) return; Debug.Log("Apodo no guardado: " + e.Message); problem.text = "No se ha podido guardar. Prueba otra vez."; }
            save.interactable = true;
        }
    }
}
