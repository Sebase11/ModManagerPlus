using Noesis;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private sealed class InlineImage
        {
            public Image View = null!;
            public FrameworkElement Anchor = null!;
            public ScrollViewer Viewport = null!;
            public long MaxPixels = 1024 * 1024;
            public string Url = string.Empty;
            public TextBlock Status = null!;
            public Texture2D? Texture;
            public WorkshopInfoRequest? Request;
            public int RequestGeneration;
            public int State; // 0 queued, 1 loading, 2 loaded, 3 failed (click status to retry).
        }
        private readonly List<InlineImage> _inlineImages = new List<InlineImage>();
        private int _activeInlineImages;
        private int _descriptionGeneration;
        private bool _pumpingInlineImages;
        private float _nextInlineCheck;
        private Coroutine? _inlineImagePump;

        private void QueueInlineImage(Image view, string url, TextBlock status, FrameworkElement anchor)
            => QueueInfoImage(view, url, status, anchor, _description, 1024 * 1024);

        private void QueueInfoImage(Image view, string url, TextBlock status, FrameworkElement anchor,
            ScrollViewer viewport, long maxPixels)
        {
            if (_closed) return;
            var item = new InlineImage { View = view, Anchor = anchor, Url = url, Status = status,
                Viewport = viewport, MaxPixels = maxPixels };
            status.Text = string.Empty;
            status.ToolTip = UiText.Text("ClickToRetryIfTheImageFailsToLoad");
            status.MouseLeftButtonDown += (s, e) =>
            {
                if (item.State != 3 || _closed) return;
                item.State = 0; _nextInlineCheck = 0f; PumpInlineImages(); e.Handled = true;
            };
            _inlineImages.Add(item);
        }

        private IEnumerator PumpDescriptionMedia()
        {
            while (!_closed)
            {
                PumpInlineImages();
                RefreshDependencyStates();
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        private void PumpInlineImages()
        {
            if (_closed || _pumpingInlineImages || Time.realtimeSinceStartup < _nextInlineCheck) return;
            _nextInlineCheck = Time.realtimeSinceStartup + 0.1f;
            _pumpingInlineImages = true;
            try
            {
                int startedLoads = 0;
                foreach (var item in _inlineImages)
                {
                    float viewportHeight = item.Viewport.ViewportHeight > 0f ? item.Viewport.ViewportHeight : item.Viewport.ActualHeight;
                    bool near = false;
                    if (item.Viewport.IsVisible && item.Anchor.IsVisible && item.Anchor.ActualHeight > 0f)
                    {
                        try
                        {
                            float top = item.Anchor.TranslatePoint(new Point(0f, 0f), item.Viewport).Y;
                            near = DescriptionMedia.NearViewport(true, top, item.Anchor.ActualHeight, viewportHeight);
                        }
                        catch { /* Hidden/detached spoiler content has no shared visual ancestor. */ }
                    }
                    if (!near && item.State == 1)
                    {
                        item.Request?.Cancel(); item.Request = null;
                        item.RequestGeneration++; item.State = 0; _activeInlineImages--;
                        item.Status.Text = string.Empty;
                    }
                    if (!near && item.State == 2)
                    {
                        item.View.Source = null;
                        if (item.Texture != null) UnityEngine.Object.Destroy(item.Texture);
                        item.Texture = null; item.State = 0;
                        item.Status.Text = string.Empty;
                    }
                    if (!near || item.State != 0 || _activeInlineImages >= 2 || startedLoads >= 2) continue;
                    startedLoads++;
                    item.State = 1; _activeInlineImages++;
                    item.Status.Text = UiText.Text("LoadingImage");
                    int generation = _descriptionGeneration;
                    int attempt = ++item.RequestGeneration;
                    item.Request = _loader.LoadImage(item.Url, (texture, error) =>
                    {
                        if (_closed || generation != _descriptionGeneration || attempt != item.RequestGeneration)
                        {
                            if (texture != null) UnityEngine.Object.Destroy(texture);
                            return;
                        }
                        _activeInlineImages--;
                        item.Request = null;
                        try
                        {
                            item.View.Source = texture == null ? null : new TextureSource(texture);
                            item.Texture = texture;
                            item.State = texture == null ? 3 : 2;
                            item.Status.Text = texture == null ? UiText.Format("ClickToRetry", error) : string.Empty;
                        }
                        catch (Exception ex)
                        {
                            item.View.Source = null; item.Texture = null; item.State = 3;
                            if (texture != null) UnityEngine.Object.Destroy(texture);
                            item.Status.Text = UiText.Format("ClickToRetry", UiText.Format("DescriptionImageDisplayFailed", ex.Message));
                            Debug.LogWarning("[ModManagerPlus] Description image display failed: " + item.Url + " — " + ex.Message);
                        }
                        PumpInlineImages();
                    }, maxPixels: item.MaxPixels);
                }
            }
            finally { _pumpingInlineImages = false; }
        }

        private void ClearInlineImages()
        {
            // All previous requests, including fallback-description media, are no longer relevant.
            foreach (var request in _requests) request.Cancel();
            _requests.Clear(); _descriptionGeneration++;
            _nextInlineCheck = 0f;
            _activeInlineImages = 0;
            foreach (var item in _inlineImages)
            {
                item.Request?.Cancel(); item.RequestGeneration++;
                item.View.Source = null;
                if (item.Texture != null) UnityEngine.Object.Destroy(item.Texture);
            }
            _inlineImages.Clear();
        }
    }
}
