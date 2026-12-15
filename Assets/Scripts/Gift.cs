using System.Collections.Generic;
using UnityEngine;

/// <summary>A single gift box that opens when the user keeps looking at it.</summary>
public class Gift : MonoBehaviour
{
    public static readonly List<Gift> All = new List<Gift>();

    public string Wish { get; private set; }
    public bool Opened { get; private set; }

    private Color _baseColor;
    private Material _material;
    private Vector3 _targetScale;

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public void Initialize(string wish, Color color)
    {
        Wish = wish;
        _baseColor = color;
        _targetScale = transform.localScale;

        var renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            // Instance the material so each gift can change color independently.
            _material = renderer.material;
            _material.color = color;
        }

        // Enlarge the hit area beyond the visible box so gaze selection is forgiving.
        var box = GetComponent<BoxCollider>();
        if (box != null)
        {
            box.size = new Vector3(1.5f, 1.5f, 1.5f);
        }
    }

    private GameObject _toy;
    public GameObject Toy => _toy;
    /// <summary>True while the user holds this toy; the gift stops driving its transform.</summary>
    public bool Held { get; set; }
    private float _toyReveal;
    private bool _toyRevealLogged;
    private Vector3 _toyHome;
    private Vector3 _toyStart;
    private Vector3 _toyTarget;
    private Vector3 _toyBaseScale;

    public void AttachToy(GameObject prefab, Color color)
    {
        if (prefab == null) return;
        _toy = Instantiate(prefab, transform.parent);
        _toy.name = "Toy " + gameObject.name;
        FitToy(_toy);
        _toyBaseScale = _toy.transform.localScale;
        _toy.transform.position = transform.position;
        _toy.transform.rotation = transform.rotation;

        var camera = Camera.main;
        var world = FindFirstObjectByType<ChristmasWorld>();
        if (world != null && world.EyeCamera != null) camera = world.EyeCamera;
        if (camera != null)
        {
            var forward = camera.transform.position - transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                _toy.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            }
        }

        var shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Texture");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        var toyMaterial = new Material(shader);
        var albedo = Resources.Load<Texture2D>("Toys/" + prefab.name + "_albedo");
        if (albedo != null)
        {
            toyMaterial.mainTexture = albedo;
            toyMaterial.color = Color.white;
            if (toyMaterial.HasProperty("_BaseColor")) toyMaterial.SetColor("_BaseColor", Color.white);
            if (toyMaterial.HasProperty("_Glossiness")) toyMaterial.SetFloat("_Glossiness", 0.15f);
        }
        else
        {
            toyMaterial.color = Color.Lerp(color, Color.white, 0.15f);
        }
        var toyRenderers = _toy.GetComponentsInChildren<Renderer>();
        foreach (var renderer in toyRenderers) renderer.sharedMaterial = toyMaterial;

        if (toyRenderers.Length > 0)
        {
            var bounds = toyRenderers[0].bounds;
            for (int i = 1; i < toyRenderers.Length; i++) bounds.Encapsulate(toyRenderers[i].bounds);
            _toy.transform.position += transform.position - bounds.center;
            // Rest the toy on top of the gift box so the open lid never hides it.
            float boxHalfHeight = transform.localScale.y * 0.5f;
            _toyHome = _toy.transform.position + Vector3.up * (boxHalfHeight + bounds.size.y * 0.5f);
        }
        else
        {
            _toyHome = _toy.transform.position + Vector3.up * 0.26f;
        }
        _toyStart = transform.position;
        _toy.transform.position = _toyStart;
        _toy.transform.localScale = Vector3.zero;
        _toy.SetActive(false);
        Debug.Log($"TOY_ATTACHED {gameObject.name} scale={_toyBaseScale:F3} home={_toyHome}");
    }

    private static void FitToy(GameObject instance)
    {
        var renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float scale = 0.32f / Mathf.Max(0.001f, bounds.size.y);
        instance.transform.localScale *= scale;
    }

    public bool Open()
    {
        if (Opened) return false;
        Opened = true;

        if (_material != null)
        {
            _material.color = new Color(1f, 0.78f, 0.24f);
            _material.EnableKeyword("_EMISSION");
            _material.SetColor("_EmissionColor", new Color(0.45f, 0.32f, 0.05f));
        }

        _targetScale = transform.localScale * 1.35f;
        if (_toy != null)
        {
            _toy.SetActive(true);
            _toyReveal = 0.001f;
            ComputeRevealTarget();
        }
        Debug.Log($"GIFT_OPENED {gameObject.name} toy={_toy != null}");
        return true;
    }

    /// <summary>
    /// Brings the toy up in front of the viewer so it stays visible and is actually
    /// within arm's reach instead of staying buried in the gift box.
    /// </summary>
    private void ComputeRevealTarget()
    {
        var camera = Camera.main;
        var world = FindFirstObjectByType<ChristmasWorld>();
        if (world != null && world.EyeCamera != null) camera = world.EyeCamera;
        if (camera == null)
        {
            _toyTarget = _toyHome;
            return;
        }

        var eye = camera.transform.position;
        var away = transform.position - eye;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
        away.Normalize();

        // Park below the gaze line and offset toward the side where the gift sits,
        // so opened toys never block the view of the tree or the VR menu.
        var rightDir = Vector3.Cross(Vector3.up, away);
        float side = Vector3.Dot(transform.position - eye, rightDir);
        side = Mathf.Clamp(side * 0.9f, -0.32f, 0.32f);
        if (Mathf.Abs(side) < 0.14f) side = 0.14f * (side >= 0f ? 1f : -1f);

        _toyTarget = eye + away * 0.50f + rightDir * side;
        _toyTarget.y = eye.y - 0.40f;
    }

    private void Update()
    {
        if (Opened)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.deltaTime * 8f);
        }

        if (_toy != null && _toyReveal > 0f && _toyReveal < 1f && !Held)
        {
            _toyReveal = Mathf.Min(1f, _toyReveal + Time.deltaTime * 1.4f);
            float t = _toyReveal;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            _toy.transform.position = Vector3.Lerp(_toyStart, _toyTarget, eased);
            _toy.transform.localScale = _toyBaseScale * eased;
            _toy.transform.Rotate(0f, Time.deltaTime * 55f, 0f, Space.Self);
            if (_toyReveal >= 1f && !_toyRevealLogged)
            {
                _toyRevealLogged = true;
                var renderers = _toy.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var revealBounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) revealBounds.Encapsulate(renderers[i].bounds);
                    Debug.Log($"TOY_REVEALED {gameObject.name} pos={_toy.transform.position} scale={_toy.transform.localScale} center={revealBounds.center} size={revealBounds.size}");
                }
            }
        }
    }
}
