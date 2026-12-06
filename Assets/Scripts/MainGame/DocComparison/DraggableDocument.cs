using UnityEngine;
using UnityEngine.EventSystems;

//code for document comparison taken from https://github.com/hacktic-dev/ReturnToSender

public class DraggableDocument : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public float finalScale = 1f;


    [SerializeField] RectTransform screenArea;       // the area papers must stay in. Empty = the parent panel
    [SerializeField] bool keepFullyInside = false;   // false = the paper's centre must stay inside, true = the whole paper
    public float returnSpeed = 3000f;                // how fast it slides back (UI units per second)

    RectTransform rt;
    Canvas canvas;
    DocumentView view;
    bool appearing = true;
    bool returning;
    Vector2 returnTarget;
    Vector2 fallbackSpawn;   // for things with no DocumentView, like sticky notes

    Vector2 SpawnPosition => view != null ? view.SpawnPosition : fallbackSpawn;

    void Awake()
    {
        rt = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        view = GetComponent<DocumentView>();

        // default to the whole canvas (the screen). The parent can be too small, so papers snapped back after a tiny drag.
        if (!screenArea && canvas) screenArea = canvas.rootCanvas.transform as RectTransform;
        fallbackSpawn = rt.anchoredPosition;
    }

    void OnEnable()
    {
        // pop-in animation each time the paper appears
        transform.localScale = new Vector3(0.001f, 0.001f, 1f);
        appearing = true;
        returning = false;
    }

    void OnDisable()
    {
        // if the desk closes mid-slide, finish the move so a paper is never left off screen
        if (returning)
        {
            rt.anchoredPosition = returnTarget;
            returning = false;
        }
    }

    void Update()
    {
        //call to move document back to the spawn point
        if (returning)
        {
            rt.anchoredPosition = Vector2.MoveTowards(rt.anchoredPosition, returnTarget, returnSpeed * Time.unscaledDeltaTime);
            if (rt.anchoredPosition == returnTarget) returning = false;
        }


        if (!appearing) return;

        //scaling documents to fit the size of the screen and UI canvas
        if (transform.localScale.x < finalScale)
        {
            float s = Time.unscaledDeltaTime * 3.5f;   // unscaled, so it still animates if the game is paused
            transform.localScale += new Vector3(s, s, 0);
        }
        else
        {
            transform.localScale = new Vector3(finalScale, finalScale, 1f);
            appearing = false;
        }
    }

    bool CanDrag()
    {
        return DocumentManager.instance != null && DocumentManager.instance.state == EState.Working;
    }

    // is the paper still inside the allowed area?
    bool IsInsideArea()
    {
        if (!screenArea) return true;

        Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(screenArea, rt);
        Rect area = screenArea.rect;

        if (keepFullyInside) return area.Contains(b.min) && area.Contains(b.max);//calculates whole area of the view document zone, find the max and min then returns the center of it
        return area.Contains(b.center);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (!CanDrag()) return;
        returning = false;              // grabbing it cancels any slide back
        transform.SetAsLastSibling();   // bring to last item dragged to the front
    }

    public void OnDrag(PointerEventData e)
    {
        if (!CanDrag()) return;
        rt.anchoredPosition += e.delta / canvas.scaleFactor;   // scaleFactor keeps it under the cursor at any resolution
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!CanDrag()) return;

        // let go outside the area: slide back to where it was dealt
        if (!IsInsideArea())
        {
            returnTarget = SpawnPosition;
            returning = true;
        }
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!CanDrag()) return;
        if (view != null) DocumentManager.instance.Select(view);
        transform.SetAsLastSibling();   // bring to front on click, not only on drag
    }
}