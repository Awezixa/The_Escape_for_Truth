using TMPro;
using UnityEngine;
using UnityEngine.UI;


public enum EDocumentType
{
    //types of docs we going to have player investigate
    Real,
    Fake,
    Printed,
}



// everything written on one paper, split by where it goes on the form
public struct DocumentContent
{
    public string type;     // next to TYPE:
    public string subject;  // next to SUBJECT:
    public string body;     // the big empty area in the middle
    public string notes;    // the ADDITIONAL NOTES lines at the bottom
}



public class DocumentView : MonoBehaviour
{
    public TMP_Text text;  // main text on documents (the body)

    [Header("Form fields (optional, made by right-click > Create Form Fields)")]
    public TMP_Text typeText;
    public TMP_Text subjectText;
    public TMP_Text notesText;

    [Header("Paper art per type (Figma: Document / Document Fake / Document Printed)")]
    public Image paperImage;        // the Image showing the paper; its stamp is what differs
    public Sprite realPaper;        // APPROVED round stamp
    public Sprite fakePaper;        // misspelt APROVED stamp
    public Sprite printedPaper;     // square stamp

    public string information { get; private set; }
    public bool isValid { get; private set; }
    public EDocumentType documentType { get; private set; }
    public SpriteRenderer documentSprite;

    public Vector2 SpawnPosition { get; private set; }
    Vector2 startPosition;
    bool startSaved;


    // fills the form. Any field box that isn't set up falls back into the body text.
    public void Initialise(DocumentContent content, bool _isInfoValid, EDocumentType _type)
    {
        string body = content.body;

        if (typeText && subjectText)
        {
            typeText.text = content.type;
            subjectText.text = content.subject;
        }
        else
        {
            body = "TYPE: " + content.type + "\nSUBJECT: " + content.subject + "\n\n" + body;
        }

        if (notesText) notesText.text = content.notes;
        else if (!string.IsNullOrEmpty(content.notes)) body += "\n\n" + content.notes;

        Initialise(body, _isInfoValid, _type);
    }

    public void Initialise(string _information, bool _isInfoValid, EDocumentType _type)
    {
        RectTransform rt = (RectTransform)transform;

        // remember where it was laid out in the editor, so repeated calls don't drift away
        if (!startSaved)
        {
            startPosition = rt.anchoredPosition;
            SpawnPosition = rt.anchoredPosition;
            startSaved = true;
        }

        information = _information;
        isValid = _isInfoValid;
        documentType = _type;


        if (text) text.text = information;

        // the stamp is baked into the paper art, so swap the whole paper for fake/printed stamps
        if (paperImage)
        {
            Sprite paper = documentType == EDocumentType.Fake ? fakePaper
                         : documentType == EDocumentType.Printed ? printedPaper
                         : realPaper;
            if (paper) paperImage.sprite = paper;
        }

        //choose doc texture
        //need review when have more sprites and see if we want do this

        //int index = Mathf.RoundToInt(Random.Range(0.5f, 4.49f));

        //int specialLetter = Mathf.RoundToInt(Random.Range(0.5f, 9.49f));

        //Texture2D tex;

        //if (specialLetter == 1)
        //{
        //    index = Mathf.RoundToInt(Random.Range(4.5f, 6.49f));
        //    tex = Resources.Load("letter" + index.ToString(), typeof(Texture2D)) as Texture2D;
        //}
        //else
        //{
        //    tex = Resources.Load("letter" + index.ToString(), typeof(Texture2D)) as Texture2D;
        //}

        ////adjust collision for thinner letters
        //if (index == 1 || index == 3 || index == 4)
        //{
        //    GetComponent<BoxCollider2D>().size = new Vector2(GetComponent<BoxCollider2D>().size.x, 3.5f);
        //}

        //letterSprite.sprite = Sprite.Create(tex, new Rect(0.0f, 0.0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));

    }


#if UNITY_EDITOR
    // Editor helper: right-click the component > Create Form Fields.
    // Makes the TYPE / SUBJECT / NOTES text boxes (copies of the body text) and fits the body text
    // into the empty middle of the paper. Positions are fractions of the paper, measured on
    // DocumentType1.png, so they follow the document if it is resized. Move them by hand afterwards if needed.
    [ContextMenu("Create Form Fields")]
    void CreateFormFields()
    {
        if (!text) { Debug.LogWarning("DocumentView: set the body Text first"); return; }
        UnityEditor.Undo.RecordObject(this, "Create Form Fields");

        if (!typeText) typeText = MakeField("TypeText");
        if (!subjectText) subjectText = MakeField("SubjectText");
        if (!notesText) notesText = MakeField("NotesText");

        Place(text, 0.09f, 0.23f, 0.90f, 0.70f, 14, 26, TextAlignmentOptions.TopLeft);
        Place(typeText, 0.175f, 0.762f, 0.88f, 0.792f, 10, 20, TextAlignmentOptions.MidlineLeft);
        Place(subjectText, 0.215f, 0.730f, 0.88f, 0.760f, 10, 20, TextAlignmentOptions.MidlineLeft);
        // starts right of the Discard button, which overlaps the paper's bottom-left corner
        Place(notesText, 0.35f, 0.055f, 0.63f, 0.115f, 8, 14, TextAlignmentOptions.TopLeft);

        // sample text so the layout can be checked in the editor; the generator replaces it in play
        text.text = "EMPLOYEE: Anna Weiss\nADDRESS: 112 Maple Street, Aldport\nDEPARTMENT: HR\nISSUED: 14/03/2023\nREFERENCE: HR-4471\n\nEmployee record checked and filed.";
        typeText.text = "Personnel Record";
        subjectText.text = "Anna Weiss";
        notesText.text = "Ref: HR-4471\nChecked by records";

        UnityEditor.EditorUtility.SetDirty(this);
    }

    TMP_Text MakeField(string fieldName)
    {
        GameObject go = Instantiate(text.gameObject, transform);
        go.name = fieldName;
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Create Form Fields");
        TMP_Text t = go.GetComponent<TMP_Text>();
        t.raycastTarget = false;   // don't get in the way of dragging the paper
        return t;
    }

    static void Place(TMP_Text t, float xMin, float yMin, float xMax, float yMax,
                      float minSize, float maxSize, TextAlignmentOptions align)
    {
        UnityEditor.Undo.RecordObject(t.rectTransform, "Create Form Fields");
        UnityEditor.Undo.RecordObject(t, "Create Form Fields");

        RectTransform r = t.rectTransform;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchorMin = new Vector2(xMin, yMin);
        r.anchorMax = new Vector2(xMax, yMax);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        r.localScale = Vector3.one;

        t.enableAutoSizing = true;
        t.fontSizeMin = minSize;
        t.fontSizeMax = maxSize;
        t.alignment = align;
        UnityEditor.EditorUtility.SetDirty(t);
    }
#endif




}
