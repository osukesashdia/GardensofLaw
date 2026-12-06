// Level 2 drag-and-drop code blocks: a palette block can be dragged (or clicked) into a slot.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GardenOfLaws
{
    public enum BlockKind { Forward, Branch, Turn, OuterLoop }

    public class BlockData
    {
        public BlockKind Kind;
        public string Arg;

        public BlockData(BlockKind kind, string arg = "") { Kind = kind; Arg = arg; }
        public BlockData Clone() => new BlockData(Kind, Arg);

        public string Text
        {
            get
            {
                switch (Kind)
                {
                    case BlockKind.Forward: return "forward(" + Arg + ")";
                    case BlockKind.Branch: return "branch(" + Arg + ")";
                    case BlockKind.Turn: return "turn(" + Arg + ")";
                    default: return "for arm in range(arms):";
                }
            }
        }

        public Color Colour => Kind == BlockKind.OuterLoop ? Palette.LoopPurple : Palette.LawBlue;
    }

    public class BlockPaletteItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public BlockData Data;
        public Action<BlockData> OnClicked;
        RectTransform ghost, canvasRect;

        public static BlockPaletteItem Create(Transform parent, float x, float y, float w, float h, BlockData data, int fontSize = 22)
        {
            var img = UIFactory.Img(parent, "Block " + data.Text, x, y, w, h, data.Colour, UIFactory.Rounded);
            img.raycastTarget = true;
            var t = UIFactory.Txt(img.transform, "T", 0, 0, w, h, data.Text, fontSize, Palette.NightSoil, TextAnchor.MiddleCenter, true);
            UIFactory.Fill(t.rectTransform);
            var item = img.gameObject.AddComponent<BlockPaletteItem>();
            item.Data = data;
            return item;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            canvasRect = (RectTransform)canvas.transform;
            var src = (RectTransform)transform;
            var go = new GameObject("BlockGhost", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvasRect, false);
            var cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.8f;
            ghost = (RectTransform)go.transform;
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.sizeDelta = src.sizeDelta;
            UIFactory.AddImage(go, Data.Colour, UIFactory.Rounded);
            var t = UIFactory.Txt(ghost, "T", 0, 0, src.sizeDelta.x, src.sizeDelta.y, Data.Text, 22, Palette.NightSoil, TextAnchor.MiddleCenter, true);
            UIFactory.Fill(t.rectTransform);
            Move(e);
        }

        public void OnDrag(PointerEventData e) => Move(e);

        public void OnEndDrag(PointerEventData e)
        {
            if (ghost != null) Destroy(ghost.gameObject);
            ghost = null;
        }

        void Move(PointerEventData e)
        {
            if (ghost == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, e.position, null, out Vector2 p))
                ghost.anchoredPosition = p;
        }

        public void OnPointerClick(PointerEventData e) => OnClicked?.Invoke(Data);
    }

    public class BlockSlot : MonoBehaviour, IDropHandler, IPointerClickHandler
    {
        public Func<BlockKind, bool> Accepts = _ => true;
        public BlockData Data;                 // null when empty
        public bool Locked;                    // a locked slot cannot be emptied or replaced
        public bool Alert;                     // pulses red (the last run failed)
        public InputField Field;               // the argument field of a Turn block, or null
        public event Action Changed;

        Image bg;
        Text emptyLabel, blockLabel;
        float w, h;

        public RectTransform Rt => (RectTransform)transform;
        public bool IsEmpty => Data == null;

        public static BlockSlot Create(Transform parent, string name, float x, float y, float w, float h, Func<BlockKind, bool> accepts)
        {
            var img = UIFactory.Img(parent, name, x, y, w, h, Palette.A(Palette.Moonlight, 0.08f), UIFactory.Rounded);
            img.raycastTarget = true;
            var s = img.gameObject.AddComponent<BlockSlot>();
            s.bg = img;
            s.w = w; s.h = h;
            s.Accepts = accepts;
            s.emptyLabel = UIFactory.Txt(img.transform, "Empty", 0, 0, w, h, "drop a block here", 22, Palette.Dim, TextAnchor.MiddleCenter);
            s.emptyLabel.fontStyle = FontStyle.Italic;
            UIFactory.Fill(s.emptyLabel.rectTransform);
            s.Refresh();
            return s;
        }

        public void OnDrop(PointerEventData e)
        {
            if (Locked || e.pointerDrag == null) return;
            var item = e.pointerDrag.GetComponent<BlockPaletteItem>();
            if (item != null) Put(item.Data);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (Locked || Data == null) return;
            Clear();
        }

        /// <summary>Put a copy of this block in the slot if it is allowed here.</summary>
        public bool Put(BlockData d, bool silent = false)
        {
            if (Locked || !Accepts(d.Kind)) return false;
            Data = d.Clone();
            Refresh();
            Sfx.Play(Sfx.Snap);
            if (!silent) Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            if (Locked) return;
            Data = null;
            Refresh();
            Changed?.Invoke();
        }

        void Refresh()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name != "Empty") Destroy(transform.GetChild(i).gameObject);
            Field = null;
            blockLabel = null;
            emptyLabel.gameObject.SetActive(Data == null);
            if (Data == null) { bg.color = Palette.A(Palette.Moonlight, 0.08f); return; }

            bg.color = Data.Colour;
            if (Data.Kind == BlockKind.Turn)
            {
                UIFactory.Txt(transform, "Open", 14, 0, 76, h, "turn(", 26, Palette.NightSoil, TextAnchor.MiddleLeft, true);
                Field = UIFactory.Inp(transform, "Arg", 88, 4, Mathf.Max(80f, w - 88 - 36), h - 8, "?", 24);
                Field.SetTextWithoutNotify(Data.Arg);
                Field.onValueChanged.AddListener(v => { if (Data != null) Data.Arg = v; Changed?.Invoke(); });
                UIFactory.Txt(transform, "Close", w - 32, 0, 24, h, ")", 26, Palette.NightSoil, TextAnchor.MiddleLeft, true);
            }
            else
            {
                blockLabel = UIFactory.Txt(transform, "Label", 0, 0, w, h, Data.Text, 26, Palette.NightSoil, TextAnchor.MiddleCenter, true);
                UIFactory.Fill(blockLabel.rectTransform);
            }
        }

        void Update()
        {
            if (!Alert) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            Color baseC = Data == null ? Palette.A(Palette.Moonlight, 0.08f) : Data.Colour;
            bg.color = Color.Lerp(baseC, Palette.EmberRed, 0.7f * k);
        }

        public void SetAlert(bool on)
        {
            Alert = on;
            if (!on) Refresh2();
        }

        void Refresh2() => bg.color = Data == null ? Palette.A(Palette.Moonlight, 0.08f) : Data.Colour;
    }
}
