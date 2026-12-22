using GameLogic.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameLogic.Localization.LanguageKey;

namespace ForestMap
{
    // Built once on first open, inside the existing safe area and raycaster.
    internal sealed class ResidentPanel
    {
        readonly ForestHudView hud;
        readonly RectTransform overlay, paper;
        readonly TMP_Text title, summary, stock, upkeep, hint, footer;
        readonly TMP_Text[] counts = new TMP_Text[4], outputs = new TMP_Text[4];
        readonly Button[] minus = new Button[4], plus = new Button[4];
        readonly Button recruit;
        readonly System.Collections.Generic.Dictionary<TMP_Text,string> fixedLabels = new();
        ForestLevel level;
        VillagePopulation Village => level.Session.Village;
        int day, progress, language = -1;
        bool moving, manage;
        public bool Visible => overlay.gameObject.activeSelf;

        public ResidentPanel(ForestHudView view)
        {
            hud = view;
            overlay = Node(view.m_safeRoot, "m_residentsRoot", 0, 0, 0, 0);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.gameObject.AddComponent<Image>().color = new Color(.05f,.09f,.06f,.53f);
            overlay.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            paper = Node(overlay, "panel", 0, 0, 1040, 706);
            Background(paper, hud.m_normal);
            // Consume background clicks without closing the panel.
            paper.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            title=Label(paper, "", -350, 288, 270, 39);
            summary = Label(paper, "", 46, 288, 542, 29);
            ActionButton("close", 407, 288, 146, forest_close, Close);
            stock = Label(paper, "", 0, 214, 946, 30);

            string[] jobs = { forest_farmer, forest_woodcutter, forest_quarrier, forest_builder };
            for (int i=0; i<jobs.Length; i++)
            {
                var job = (VillageJob)i;
                int y = 127 - i * 78;
                fixedLabels.Add(Label(paper, "", -365, y, 222, 30),jobs[i]);
                minus[i] = ActionButton("minus"+i, -168, y, 78, "-", () => Assign(job,-1));
                counts[i] = Label(paper, "", -78, y, 86, 34);
                plus[i] = ActionButton("plus"+i, 12, y, 78, "+", () => Assign(job,1));
                outputs[i] = Label(paper, "", 275, y, 418, 26);
            }
            upkeep = Label(paper, "", 0, -170, 942, 24);
            hint = Label(paper, "", 0, -223, 944, 25);
            footer = Label(paper, "", 0, -281, 932, 25);
            recruit = ActionButton("recruit", 0, -282, 430, forest_recruit,
                () => { Village.Recruit(); Refresh(true); });
        }

        public void Open(ForestLevel map, bool village)
        {
            level = map;
            manage = village;
            recruit.gameObject.SetActive(manage);
            footer.gameObject.SetActive(!manage);
            for (int i=0; i<counts.Length; i++)
            {
                minus[i].gameObject.SetActive(manage);
                plus[i].gameObject.SetActive(manage);
            }
            overlay.gameObject.SetActive(true);
            Refresh(true);
        }

        public void Close()
        {
            if (overlay) overlay.gameObject.SetActive(false);
            level = null;
        }

        void Assign(VillageJob job, int delta)
        {
            Village.AssignBasic(job, delta);
            Refresh(true);
        }

        public void Refresh(bool force=false)
        {
            var v = Village;
            string GetLocalText(string key) => GameLocalizationManager.GetTextAtIndex(key,language);
            int current = level.LanguageIndex;
            if (language != current)
            {
                language = current;
                foreach (var entry in fixedLabels)
                    entry.Key.text = GetLocalText(entry.Value);
                force = true;
            }
            if (!force && day==v.Day && progress==v.Progress && moving==level.Session.Moving) return;
            day = v.Day;
            progress = v.Progress;
            moving = level.Session.Moving;
            string Format(string key, params object[] values) => string.Format(GetLocalText(key), values);
            title.text=GetLocalText(manage ? forest_village_jobs : forest_overview);
            summary.text = Format(forest_population,v.Population,v.Housing)+"    "+Format(forest_idle,v.Idle);
            string food = GetLocalText(forest_food), wood = GetLocalText(forest_wood), stone = GetLocalText(forest_stone);
            stock.text = $"{Format(forest_day,day)}      {food} {v.Food}      {wood} {v.Wood}      {stone} {v.Stone}";
            for (int i=0; i<counts.Length; i++)
            {
                var job = (VillageJob)i;
                int n = manage ? v.BasicWorkers(job) : v.Workers(job);
                int max = manage ? v.BasicCapacity(job) : v.Capacity(job);
                counts[i].text = job==VillageJob.Builder ? n.ToString() : $"{n}/{max}";
                minus[i].interactable = n>0;
                plus[i].interactable = v.Idle>0 && n<max;
                if (job!=VillageJob.Builder)
                    outputs[i].text = Format(forest_daily, (manage ? v.BasicOutput(job) : v.Output(job))+" "+(i==0 ? food : i==1 ? wood : stone));
            }
            outputs[(int)VillageJob.Builder].text = !v.Building ? GetLocalText(forest_rest) :
                v.Workers(VillageJob.Builder)==0 ? GetLocalText(forest_need_builder) : Format(forest_progress,v.Progress);
            upkeep.text = Format(forest_upkeep,v.Population)+(v.Shortage ? "    "+GetLocalText(forest_shortage) : "");
            recruit.interactable = v.CanRecruit;
            hint.text = manage ? (v.Population>=v.Housing ? GetLocalText(forest_capacity) :
                Format(forest_home_cost,VillagePopulation.RecruitFood)) :
                GetLocalText(forest_explorer)+"  1     "+GetLocalText(moving ? forest_exploring : forest_rest);
            footer.text = GetLocalText(forest_village_hint);
        }

        static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.gameObject.layer = parent.gameObject.layer;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition = new Vector2(x,y);
            return rt;
        }

        static Image Background(RectTransform root, Sprite sprite)
        {
            var image = root.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        TMP_Text Label(Transform parent, string text, int x, int y, int width, int size)
        {
            var label = Node(parent,"m_text",x,y,width,54).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = hud.m_residentFont;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.color = new Color(.29f,.145f,.047f);
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = size;
            label.text = text;
            return label;
        }

        Button ActionButton(string name, int x, int y, int width, string text, UnityEngine.Events.UnityAction action)
        {
            var root = Node(paper,"m_"+name,x,y,width,66);
            var image = Background(root,hud.m_green);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            var caption = Label(root,text,0,0,width-24,30);
            caption.color = Color.white;
            if (text.StartsWith("forest_",System.StringComparison.Ordinal)) fixedLabels.Add(caption,text);
            return button;
        }
    }
}
