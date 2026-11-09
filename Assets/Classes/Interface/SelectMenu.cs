using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;

public class SelectMenu : UIMenuParent
{
    public static SelectMenu Instance;

    public TextElement title;
    public Button doneButton;

    object currentResult;

    public Dictionary<Type, VisualElement> inputElements;

    void InitializeDocument()
    {
        VisualElement root = document.rootVisualElement;

        title = root.Q("title") as TextElement;

        doneButton = root.Q("done") as Button;

        GameInterface.SearchTextField textField = new GameInterface.SearchTextField(root.Q("textfield") as TextField);

        inputElements = new Dictionary<Type, VisualElement>()
        {
            {typeof(string), textField.field as VisualElement}
        };

        textField.OnTextChanged += newValue => currentResult = newValue;

        EscapeMenu.ConnectLocalization(doneButton as TextElement, "done");
    }

    public void StartSession<T>(string titleTextId, Action<T> onComplete, int minSize, int maxSize = int.MaxValue)
    {
        VisualElement inputElement;

        if (!inputElements.TryGetValue(typeof(T), out inputElement)) return;

        LocalizedString localizationString = new LocalizedString("UI", titleTextId);

        LocalizedString.ChangeHandler changeHandler = LocalizedStrings.ConnectLocalization(localizationString, value => title.text = value);

        EventCallback<ClickEvent> doneEvent = null;

        doneEvent = evt => {
            if (typeof(T) == typeof(string))
            {
                if (currentResult as string == null || ((string)currentResult).Length < minSize) return;
            }

            localizationString.StringChanged -= changeHandler;

            onComplete?.Invoke((T)currentResult);

            Visible = false;

            doneButton.UnregisterCallback<ClickEvent>(doneEvent);
        };

        doneButton.RegisterCallback<ClickEvent>(doneEvent);

        foreach (var (_, element) in inputElements)
        {
            element.style.display = element == inputElement ? DisplayStyle.Flex : DisplayStyle.None;
        }

        Visible = true;
    }

    protected override void Awake()
    {
        base.Awake();

        InitializeDocument();

        SelectMenu.Instance = this;

        Visible = false;
    }
}
