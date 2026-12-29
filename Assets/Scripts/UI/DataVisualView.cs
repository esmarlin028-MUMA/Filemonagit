using UnityEngine;
using UnityEngine.UI;

// Bind existing scene targets without touching the gameplay data.
public sealed class DataVisualView : MonoBehaviour
{
    [SerializeField] private VisualCatalog catalog;
    [SerializeField] private Image image;
    [SerializeField] private SpriteRenderer worldSprite;
    [SerializeField] private Transform prefabParent;
    private GameObject instance;

    public bool Show(ScriptableObject data)
    {
        Clear();
        if (catalog == null)
            catalog = VisualCatalog.LoadDefault();
        if (catalog == null)
            return false;

        VisualCatalog.Visual visual = default;
        bool found = data switch
        {
            ChapterData chapter => catalog.TryGet(chapter, out visual),
            CropData crop => catalog.TryGet(crop, out visual),
            RecipeData recipe => catalog.TryGet(recipe, out visual),
            _ => false
        };
        if (!found)
            return false;

        if (visual.sprite != null && image != null)
        {
            image.sprite = visual.sprite;
            image.enabled = true;
        }
        if (visual.sprite != null && worldSprite != null)
        {
            worldSprite.sprite = visual.sprite;
            worldSprite.enabled = true;
        }
        if (visual.prefab != null && prefabParent != null)
            instance = Instantiate(visual.prefab, prefabParent, false);

        return instance != null || (visual.sprite != null && (image != null || worldSprite != null));
    }

    public void Clear()
    {
        if (image != null)
        {
            image.sprite = null;
            image.enabled = false;
        }
        if (worldSprite != null)
        {
            worldSprite.sprite = null;
            worldSprite.enabled = false;
        }
        if (instance != null)
        {
            instance.SetActive(false);
            Destroy(instance);
            instance = null;
        }
    }

    private void OnDestroy() => Clear();
}
