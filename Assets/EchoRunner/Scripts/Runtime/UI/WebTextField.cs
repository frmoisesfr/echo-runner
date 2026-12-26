using System;
using TMPro;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace EchoRunner
{
    /// <summary>
    /// En la web, escribe en un campo nativo del navegador situado sobre el campo de TextMesh Pro: abre el teclado del móvil
    /// y admite tildes, autocorrección y pegar. En el editor y otras plataformas no hace nada.
    /// </summary>
    [RequireComponent(typeof(TMP_InputField))]
    public class WebTextField : MonoBehaviour
    {
#pragma warning disable CS0067   // solo se usa en la web
        public event Action Submitted;
#pragma warning restore CS0067
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoFieldOpen(string text, int max);
        [DllImport("__Internal")] static extern void EchoFieldPlace(float x, float y, float w, float h);
        [DllImport("__Internal")] static extern int EchoFieldSent();
        [DllImport("__Internal")] static extern string EchoFieldValue();
        [DllImport("__Internal")] static extern void EchoFieldClose();

        TMP_InputField field; readonly Vector3[] corners = new Vector3[4]; string shown;

        public void Open()
        {
            field = GetComponent<TMP_InputField>(); field.enabled = false; field.textViewport.gameObject.SetActive(false); shown = field.text;
            WebGLInput.captureAllKeyboardInput = false; EchoFieldOpen(shown, field.characterLimit); Place();
        }

        void Place()
        {
            // el lienzo es Overlay: las esquinas ya están en píxeles de pantalla
            ((RectTransform)transform).GetWorldCorners(corners); Vector2 a = corners[0], b = corners[2];
            EchoFieldPlace(a.x / Screen.width, 1f - b.y / Screen.height, (b.x - a.x) / Screen.width, (b.y - a.y) / Screen.height);
        }

        void LateUpdate()
        {
            if (!field) return; Place(); string now = EchoFieldValue(); if (now != shown) { shown = now; field.text = now; }
            if (EchoFieldSent() == 1) Submitted?.Invoke();
        }

        void OnDisable() { if (!field) return; field = null; EchoFieldClose(); WebGLInput.captureAllKeyboardInput = true; }
#else
        public void Open() { var f = GetComponent<TMP_InputField>(); f.Select(); f.ActivateInputField(); }
#endif
    }
}
