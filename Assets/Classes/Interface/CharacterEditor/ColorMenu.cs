using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityExtens;
using StringsLocalization;
using UILabelElements;

public class ColorMenu : UIMenuParent
{
    public static ColorMenu Instance;

    public delegate void ColorChanged(Color color);

    public Color currentColor;

    ColorChanged currentEvent;

    public void SelectColor(ColorChanged colorChanged, Color startColor)
    {
        Visible = true;

        currentEvent = colorChanged;

        ChangeColor(startColor, true);

        Vector2 mousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        Vector2 localUIPos = RuntimePanelUtils.ScreenToPanel(document.rootVisualElement.panel, mousePos);

        float panelWidth = document.rootVisualElement.panel.visualTree.layout.width;
        float panelHeight = document.rootVisualElement.panel.visualTree.layout.height;

        float mouseX = localUIPos.x - Mathf.Max(0, localUIPos.x + rootWidth - panelWidth);
        float mouseY = localUIPos.y - Mathf.Max(0, localUIPos.y + rootHeight - panelHeight);

        document.rootVisualElement.style.position = Position.Absolute;
        document.rootVisualElement.style.left = mouseX;
        document.rootVisualElement.style.top = mouseY;
    }

    public Slider hueSlider;
    public Slider saturateSlider;
    public Slider valueSlider;
    public GameInterface.SearchTextField hexField; 

    public VisualElement hueBg, satBg, vBg;

    public float rootWidth, rootHeight;

    void Initialize()
    {
        VisualElement root = document.rootVisualElement;

        hueSlider = root.Q("hueslider") as Slider;
        saturateSlider = root.Q("saturateslider") as Slider;
        valueSlider = root.Q("valueslider") as Slider;

        hexField = new GameInterface.SearchTextField(root.Q("hexfield") as TextField);

        hueBg = hueSlider.Q("unity-drag-container");
        satBg = saturateSlider.Q("unity-drag-container");
        vBg = valueSlider.Q("unity-drag-container");

        EventCallback<ChangeEvent<float>> sliderChangeEvent = evt => {
            Color color = Color.HSVToRGB(hueSlider.value, saturateSlider.value, valueSlider.value);

            ChangeColor(color);
        };

        hueSlider.RegisterValueChangedCallback(sliderChangeEvent);
        saturateSlider.RegisterValueChangedCallback(sliderChangeEvent);
        valueSlider.RegisterValueChangedCallback(sliderChangeEvent);

        hexField.OnTextChanged += newValue => {
            if (newValue.Length == 6 && ColorUtility.TryParseHtmlString($"#{newValue}", out Color newColor))
            {
                ChangeColor(newColor.RGB(), true, false);
            }
        };

        root.Query("cpreset").ForEach(preset => preset.RegisterCallback<ClickEvent>(evt => ChangeColor(preset.resolvedStyle.backgroundColor, true)));

        Button doneButton = root.Q("donebutton") as Button;

        EscapeMenu.ConnectLocalization(doneButton, "done");

        doneButton.RegisterCallback<ClickEvent>(evt => {
            currentEvent = null;
            Visible = false;
        });

        Visible = false;
    }

    public void GenerateHSVTextures()
    {
        const int width = 256;
        const int height = 1;

        Texture2D hueTex = new Texture2D(width, height, TextureFormat.RGB24, false);
        Texture2D satTex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color[] huePixels = new Color[width];
        Color[] satPixels = new Color[width];

        for (int x = 0; x < width; x++)
        {
            float step = (float)x / (width - 1);

            huePixels[x] = Color.HSVToRGB(step, 1f, 1f);
            satPixels[x] = Color.white.RGB(1 - step);
        }

        hueTex.SetPixels(huePixels);
        hueTex.Apply();

        satTex.SetPixels(satPixels);
        satTex.Apply();

        hueBg.style.backgroundImage = Background.FromTexture2D(hueTex);
        satBg.style.backgroundImage = Background.FromTexture2D(satTex);
        vBg.style.backgroundImage = Background.FromTexture2D(satTex);

        satBg.style.unityBackgroundImageTintColor = Color.white;
        vBg.style.unityBackgroundImageTintColor = Color.black;
    }

    public static Color InverseColor(Color color, float alpha = 1f)
    {
        return new Color(1 - color.r , 1 - color.g, 1 - color.b, alpha);
    }

    void BorderColor(VisualElement element, Color color)
    {
        element.style.borderLeftColor = color;
        element.style.borderTopColor = color;
        element.style.borderRightColor = color;
        element.style.borderBottomColor = color;
    }

    public void ChangeColor(Color color, bool moveSliders = false, bool changeHex = true)
    {
        Color.RGBToHSV(color, out float H, out float S, out float V);

        satBg.style.backgroundColor = Color.HSVToRGB(H, 1, 1);
        vBg.style.backgroundColor = Color.HSVToRGB(H, S, 1);

        Color hueBorder = ColorMenu.InverseColor(Color.HSVToRGB(H, 1, 1));
        Color satBorder = ColorMenu.InverseColor(Color.HSVToRGB(H, S, 1));
        Color vBorder   = ColorMenu.InverseColor(Color.HSVToRGB(H, S, V));

        VisualElement hueDragger = hueBg.Q("unity-dragger");
        VisualElement satDragger = satBg.Q("unity-dragger");
        VisualElement vDragger = vBg.Q("unity-dragger");

        BorderColor(hueDragger, hueBorder);
        BorderColor(satDragger, satBorder);
        BorderColor(vDragger, vBorder);

        if (moveSliders)
        {
            hueSlider.value = H;
            saturateSlider.value = S;
            valueSlider.value = V;
        }
        if (changeHex)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);

            hexField.field.value = hex;
        }

        currentEvent?.Invoke(color);

        currentColor = color;
    }

    protected override void Awake()
    {
        base.Awake();

        ColorMenu.Instance = this;

        Initialize();
        GenerateHSVTextures();
    }
}
