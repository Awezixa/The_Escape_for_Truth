using System.Collections.Generic;
using UnityEngine;

public class DocumentGenerator : MonoBehaviour
{

    // a document you write yourself, shown exactly as typed
    [System.Serializable]
    public class HandwrittenDocument
    {
        public string name;
        public string address;
        public string city;
        public bool isValid = true;
        public EDocumentType type = EDocumentType.Real;
    }

    // one kind of HR form: what goes after TYPE: and the line written under the details
    [System.Serializable]
    public class FormType
    {
        public string title;
        [TextArea] public string line;
    }

    //lists for info to go on docs, need figure out what to put on. change lists as well
    public List<string> firstNames = new List<string> { "Anna", "Tomas", "Mira", "Jonas" };
    public List<string> surnames = new List<string> { "Weiss", "Reyes", "Okafor", "Berg" };
    public List<string> streetFirstWords = new List<string> { "Maple", "Harbour", "Station" };
    public List<string> streetLastWords = new List<string> { "Street", "Road", "Lane" };
    public List<string> cities = new List<string> { "Aldport", "Brightmoor", "Carrow" };
    public List<string> fakeCities = new List<string> { "Zzyzx", "Nowhereton" };

    [Header("Form text")]
    // the paper art has DEPARTMENT: HR printed on it, so every document is an HR form
    public string department = "HR";
    public List<string> wrongDepartments = new List<string> { "Finance", "Logistics", "Facilities", "Accounts" };
    public List<FormType> formTypes = new List<FormType>
    {
        new FormType { title = "Personnel Record",     line = "Employee record checked and filed.\nNo further action required." },
        new FormType { title = "Transfer Request",     line = "Employee to be moved to another floor.\nEffective from the date of issue." },
        new FormType { title = "Leave Application",    line = "Request for 5 days of leave.\nSigned off by line manager." },
        new FormType { title = "Security Clearance",   line = "Clearance raised to Level 2.\nAccess to restricted floors granted." },
        new FormType { title = "Badge Renewal",        line = "New access badge issued.\nOld badge returned and destroyed." },
        new FormType { title = "Disciplinary Notice",  line = "Employee found in a restricted area.\nWarning issued and kept on file." },
        new FormType { title = "Overtime Claim",       line = "12 hours of overtime claimed.\nTo be paid with next salary." },
    };
    public int firstIssueYear = 2019;
    public int lastIssueYear = 2025;

    //if want to generate a hand written note
    public List<HandwrittenDocument> handwritten = new List<HandwrittenDocument>();
    [Range(0f, 1f)] public float handwrittenChance = 0.3f;   // chance of picking one of yours

    //chance of getting a fake doc
    [Range(0f, 1f)] public float baseFlawChance = 0.35f;     // chance a random document is flawed
    public float flawChancePerLevel = 0.05f;

    int difficulty = 0;
    //things can add and change to make fake docs. Every kind can turn up in every level.
    enum Flaw
    {
        FakeStamp, PrintedStamp,                    // need the stamp art to be visible
        MissingName, MissingAddress, FakeCity,
        ImpossibleDate,                             // e.g. 31/02 or month 13
        WrongReference,                             // notes reference doesn't match the body
        WrongDepartment,                            // body says a department other than the printed HR
        SpellingSlip,                               // one official word misspelt
    }

    // official words a fake can get wrong, with the misspelling to use
    static readonly string[,] spellingSlips =
    {
        { "EMPLOYEE", "EMPLOYE" }, { "ADDRESS", "ADRESS" }, { "REFERENCE", "REFERANCE" },
        { "DEPARTMENT", "DEPARTMNET" }, { "ISSUED", "ISUED" }, { "Employee", "Empolyee" },
        { "Personnel", "Personel" }, { "Security", "Secruity" }, { "Clearance", "Clearence" },
        { "restricted", "restriced" }, { "manager", "manger" }, { "Request", "Reqest" },
    };

    public void SetDifficulty(int newDifficulty) => difficulty = newDifficulty;

    public void Generate(DocumentView doc, DocumentRequest request = null)
    {
        // what the pickup says this paper must be. No pickup means leave it to chance.
        DocValidity want = request != null ? request.validity : DocValidity.Random;

        // 1. sometimes use one you wrote yourself, but only one that matches what's wanted
        if (handwritten.Count > 0 && Random.value < handwrittenChance)
        {
            HandwrittenDocument h = PickHandwritten(want);
            if (h != null)
            {
                FormType hf = PickForm();
                string hRef = MakeReference();
                doc.Initialise(new DocumentContent
                {
                    type = hf.title,
                    subject = h.name,
                    body = BuildBody(h.name, h.address + ", " + h.city, department, MakeDate(), hRef, hf.line),
                    notes = "Ref: " + hRef + "\nChecked by records",
                }, h.isValid, h.type);
                return;
            }
        }

        // 2. otherwise build a random, correct document
        string firstName = Pick(firstNames);
        string surname = Pick(surnames);
        string houseNumber = Random.Range(1, 420).ToString();
        string streetFirst = Pick(streetFirstWords);
        string streetLast = Pick(streetLastWords);
        string city = Pick(cities);
        FormType form = PickForm();
        string date = MakeDate();
        string reference = MakeReference();
        string notesReference = reference;
        string dept = department;
        bool misspell = false;
        EDocumentType type = EDocumentType.Real;
        bool valid = true;

        // 3. break it if the pickup says so, or by chance when nothing is forced
        float flawChance = baseFlawChance + flawChancePerLevel * difficulty;
        bool flawed = want == DocValidity.Invalid || (want == DocValidity.Random && Random.value < flawChance); //Deals and makes sure fakes are invalid.
                                                                                                                // also deals random to bonus papers in archive room
        Flaw flaw = Flaw.FakeStamp;
        if (flawed)
        {
            valid = false;
            flaw = (Flaw)Random.Range(0, System.Enum.GetValues(typeof(Flaw)).Length);

            switch (flaw)
            {
                case Flaw.FakeStamp:
                    type = EDocumentType.Fake;
                    break;
                case Flaw.PrintedStamp:
                    type = EDocumentType.Printed;
                    break;
                case Flaw.MissingName:
                    if (Random.value < 0.5f) firstName = ""; else surname = "";
                    break;
                case Flaw.MissingAddress:
                    int roll = Random.Range(0, 3);
                    if (roll == 0) houseNumber = "";
                    else if (roll == 1) streetFirst = "";
                    else streetLast = "";
                    break;
                case Flaw.FakeCity:
                    city = Pick(fakeCities);
                    break;
                case Flaw.ImpossibleDate:
                    date = MakeImpossibleDate();
                    break;
                case Flaw.WrongReference:
                    notesReference = AlterReference(reference);
                    break;
                case Flaw.WrongDepartment:
                    dept = Pick(wrongDepartments);
                    break;
                case Flaw.SpellingSlip:
                    misspell = true;
                    break;
            }
        }

        // 4. assemble the text, tidying any gaps left by removed parts
        string fullName = (firstName + " " + surname).Trim();
        string street = (houseNumber + " " + streetFirst + " " + streetLast).Replace("  ", " ").Trim();

        DocumentContent content = new DocumentContent
        {
            type = form.title,
            subject = fullName,
            body = BuildBody(fullName, street + ", " + city, dept, date, reference, form.line),
            notes = "Ref: " + notesReference + "\nChecked by records",
        };
        if (misspell) content = Misspell(content);

        doc.Initialise(content, valid, type);
        Debug.Log("Generated: " + form.title + " | " + fullName + " | " + street + " | " + city
                  + " | valid = " + valid + (flawed ? " | flaw = " + flaw : ""));
    }

    static string BuildBody(string name, string address, string dept, string date, string reference, string line)
    {
        return "EMPLOYEE: " + name +
               "\nADDRESS: " + address +
               "\nDEPARTMENT: " + dept +
               "\nISSUED: " + date +
               "\nREFERENCE: " + reference +
               "\n\n" + line;
    }

    FormType PickForm()
    {
        if (formTypes == null || formTypes.Count == 0) return new FormType { title = "Personnel Record", line = "" };
        return formTypes[Random.Range(0, formTypes.Count)];
    }

    // dd/mm/yyyy, always a real date (days 1-28 so every month works)
    string MakeDate()
    {
        return Random.Range(1, 29).ToString("00") + "/" + Random.Range(1, 13).ToString("00") + "/" + Year();
    }

    // a date that can't exist: 30th/31st February, month 13, or day 32
    string MakeImpossibleDate()
    {
        switch (Random.Range(0, 3))
        {
            case 0: return Random.Range(30, 32) + "/02/" + Year();
            case 1: return Random.Range(1, 29).ToString("00") + "/13/" + Year();
            default: return "32/" + Random.Range(1, 13).ToString("00") + "/" + Year();
        }
    }

    int Year() => Random.Range(firstIssueYear, Mathf.Max(firstIssueYear, lastIssueYear) + 1);

    string MakeReference() => department + "-" + Random.Range(1000, 10000);

    // same reference with two neighbouring digits swapped (or one digit changed), so it looks close
    static string AlterReference(string reference)
    {
        char[] c = reference.ToCharArray();
        int start = reference.LastIndexOf('-') + 1;
        for (int tries = 0; tries < 10; tries++)
        {
            int i = Random.Range(start, c.Length - 1);
            if (c[i] != c[i + 1])
            {
                (c[i], c[i + 1]) = (c[i + 1], c[i]);
                return new string(c);
            }
        }
        int last = c.Length - 1;
        c[last] = c[last] == '9' ? '0' : (char)(c[last] + 1);
        return new string(c);
    }

    // misspells one official word that is actually on this document
    static DocumentContent Misspell(DocumentContent content)
    {
        var options = new List<int>();
        for (int i = 0; i < spellingSlips.GetLength(0); i++)
            if (content.body.Contains(spellingSlips[i, 0]) || content.type.Contains(spellingSlips[i, 0]))
                options.Add(i);
        if (options.Count == 0) return content;

        int pick = options[Random.Range(0, options.Count)];
        string right = spellingSlips[pick, 0], wrong = spellingSlips[pick, 1];
        if (content.type.Contains(right) && (Random.value < 0.5f || !content.body.Contains(right)))
            content.type = ReplaceFirst(content.type, right, wrong);
        else
            content.body = ReplaceFirst(content.body, right, wrong);
        return content;
    }

    static string ReplaceFirst(string s, string find, string replace)
    {
        int i = s.IndexOf(find, System.StringComparison.Ordinal);
        return i < 0 ? s : s.Substring(0, i) + replace + s.Substring(i + find.Length);
    }

#if UNITY_EDITOR
    // Play-mode check: right-click the component to see a freshly generated paper on the desk.
    // Shows the desk without going to the work station; everything resets when Play stops.
    [ContextMenu("Preview Fake Document")] void PreviewFake() => Preview(DocValidity.Invalid);
    [ContextMenu("Preview Real Document")] void PreviewReal() => Preview(DocValidity.Valid);

    void Preview(DocValidity validity)
    {
        if (!Application.isPlaying) { Debug.LogWarning("DocumentGenerator: preview only works in Play mode"); return; }
        DocumentView view = FindFirstObjectByType<DocumentView>(FindObjectsInactive.Include);
        if (!view) { Debug.LogWarning("DocumentGenerator: no DocumentView in the scene"); return; }

        for (Transform t = view.transform; t != null; t = t.parent) t.gameObject.SetActive(true);
        Generate(view, new DocumentRequest(validity));
    }
#endif

    HandwrittenDocument PickHandwritten(DocValidity want)
    {
        var matches = new List<HandwrittenDocument>();
        foreach (HandwrittenDocument h in handwritten)
        {
            if (want == DocValidity.Random || h.isValid == (want == DocValidity.Valid))
                matches.Add(h);
        }
        return matches.Count > 0 ? matches[Random.Range(0, matches.Count)] : null;
    }



    string Pick(List<string> list)
    {
        if (list == null || list.Count == 0) return "";
        return list[Random.Range(0, list.Count)];
    }
}
