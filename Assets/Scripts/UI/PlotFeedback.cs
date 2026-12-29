using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class PlotFeedback : MonoBehaviour
{
    private SpriteRenderer flash;
    private Vector3 restingScale;
    private bool pulsing;
    private Animator animator;

    private void Awake()
    {
        var controller = Resources.Load<RuntimeAnimatorController>("PlotPulse");
        if (controller == null || GetComponent<Animator>() != null)
            return;
        animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.enabled = false;
    }

    public void Water()
    {
        ResetVisual();
        if (isActiveAndEnabled)
            StartCoroutine(Pulse());
    }

    private IEnumerator Pulse()
    {
        restingScale = transform.localScale;
        pulsing = true;
        if (animator != null && restingScale == Vector3.one)
        {
            animator.enabled = true;
            animator.Play("Base Layer.Water", 0, 0);
            yield return new WaitForSeconds(.18f);
            animator.enabled = false;
        }
        else for (float t = 0; t < 1; t += Time.deltaTime / .18f)
        {
            float amount = Mathf.Sin(t * Mathf.PI);
            transform.localScale = Vector3.Scale(restingScale, new Vector3(1 + .06f * amount, 1 - .08f * amount, 1));
            yield return null;
        }
        transform.localScale = restingScale;
        pulsing = false;
    }

    public void Harvest(Sprite previous)
    {
        ResetVisual();
        if (!isActiveAndEnabled || previous == null)
            return;
        if (flash == null)
        {
            var source = GetComponent<SpriteRenderer>();
            var child = new GameObject("Destello");
            child.transform.SetParent(transform, false);
            child.layer = gameObject.layer;
            flash = child.AddComponent<SpriteRenderer>();
            flash.sortingLayerID = source.sortingLayerID;
            flash.sortingOrder = source.sortingOrder + 1;
        }
        flash.sprite = previous;
        StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        for (float t = 0; t < 1; t += Time.deltaTime / .24f)
        {
            flash.color = new Color(2.5f, 2.1f, 1.3f, 1 - t);
            flash.transform.localScale = Vector3.one * (1 + .2f * t);
            flash.transform.localPosition = Vector3.up * (.18f * t);
            yield return null;
        }
        flash.sprite = null;
    }

    private void OnDisable() => ResetVisual();

    public void ResetVisual()
    {
        StopAllCoroutines();
        if (animator != null)
            animator.enabled = false;
        if (pulsing)
            transform.localScale = restingScale;
        pulsing = false;
        if (flash != null)
            flash.sprite = null;
    }
}
