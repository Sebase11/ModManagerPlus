using Noesis;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModManagerPlus
{
    internal sealed partial class ModInfoWindow
    {
        private readonly TranslateTransform _galleryTranslation = new TranslateTransform();
        private readonly TranslateTransform _outgoingTranslation = new TranslateTransform();
        private Texture2D? _galleryOutgoingTexture;
        private Coroutine? _galleryAnimation;

        private readonly List<WorkshopPreview> _previews = new List<WorkshopPreview>();
        private WorkshopInfoRequest? _galleryRequest;

        private Texture2D? _galleryTexture;

        private int _galleryIndex;
        private int _galleryGeneration;

        private void NoGallery(string message)
        {
            _galleryRow.Height = new GridLength(34f);
            _galleryViewport.Visibility = Visibility.Collapsed;
            _galleryStatus.Text = message;
            _previous.IsEnabled = _next.IsEnabled = false;
        }

        private void SelectPreview(int index)
        {
            if (_closed || _previews.Count == 0) return;
            int direction = index < _galleryIndex ? -1 : 1;
            _galleryIndex = (index + _previews.Count) % _previews.Count;
            int generation = ++_galleryGeneration;
            _galleryRequest?.Cancel();
            StopGalleryTransition();
            // Keep the current image visible while the next one downloads.
            _galleryViewport.Visibility = Visibility.Visible;
            _galleryRow.Height = GridLength.Auto;
            UpdateGallerySize();
            _previous.IsEnabled = _next.IsEnabled = _previews.Count > 1;
            var preview = _previews[_galleryIndex];
            string prefix = (_galleryIndex + 1) + " / " + _previews.Count;
            _galleryStatus.Text = prefix + (preview.IsImage ? UiText.Text("Loading2") : UiText.Format("ClickHereToOpen", " · " + preview.Label));
            _galleryStatus.ToolTip = preview.IsImage ? preview.Label : UiText.Text("OpenPreviewInYourBrowser");
            if (!preview.IsImage)
            {
                ClearGalleryImage();
                return;
            }
            _galleryRequest = _loader.LoadImage(preview.Url, (texture, error) =>
            {
                if (_closed || generation != _galleryGeneration)
                {
                    if (texture != null) UnityEngine.Object.Destroy(texture);
                    return;
                }
                if (texture != null) TransitionToGalleryImage(texture, direction, generation);
                else ClearGalleryImage();
                _galleryStatus.Text = prefix + " · " + (texture == null ? UiText.Format("GalleryImageFailed", error) : preview.Label);
            });
        }

        private void TransitionToGalleryImage(Texture2D texture, int direction, int generation)
        {
            StopGalleryTransition();
            _galleryOutgoingTexture = _galleryTexture;
            _galleryOutgoing.Source = _galleryOutgoingTexture == null ? null : new TextureSource(_galleryOutgoingTexture);
            _galleryOutgoing.Opacity = _galleryOutgoingTexture == null ? 0f : 1f;
            _galleryTexture = texture;
            _gallery.Source = new TextureSource(texture);
            _gallery.Opacity = 0f;
            _galleryTranslation.X = direction * 18f;
            _galleryAnimation = _loader.StartCoroutine(AnimateGallery(direction, generation));
        }

        private IEnumerator AnimateGallery(int direction, int generation)
        {
            const float duration = 0.18f;
            float started = Time.realtimeSinceStartup;
            while (!_closed && generation == _galleryGeneration)
            {
                float elapsed = Time.realtimeSinceStartup - started;
                float progress = DescriptionMedia.TransitionProgress(elapsed, duration);
                _gallery.Opacity = progress;
                _galleryTranslation.X = direction * 18f * (1f - progress);
                _galleryOutgoing.Opacity = _galleryOutgoingTexture == null ? 0f : 1f - progress;
                _outgoingTranslation.X = -direction * 18f * progress;
                if (elapsed >= duration) break;
                yield return null;
            }
            if (_closed || generation != _galleryGeneration) yield break;
            _galleryAnimation = null;
            ReleaseOutgoingGalleryImage();
            _gallery.Opacity = 1f;
            _galleryTranslation.X = 0f;
        }

        private void ReleaseOutgoingGalleryImage()
        {
            _galleryOutgoing.Source = null;
            _galleryOutgoing.Opacity = 0f;
            _outgoingTranslation.X = 0f;
            if (_galleryOutgoingTexture != null) UnityEngine.Object.Destroy(_galleryOutgoingTexture);
            _galleryOutgoingTexture = null;
        }

        private void StopGalleryTransition()
        {
            if (_galleryAnimation != null) _loader.StopCoroutine(_galleryAnimation);
            _galleryAnimation = null;
            ReleaseOutgoingGalleryImage();
            _gallery.Opacity = 1f;
            _galleryTranslation.X = 0f;
        }

        private void ClearGalleryImage()
        {
            StopGalleryTransition();
            _gallery.Source = null;
            if (_galleryTexture != null) UnityEngine.Object.Destroy(_galleryTexture);
            _galleryTexture = null;
        }

        private void UpdateGallerySize()
        {
            if (_closed) return;
            // Size the panel from the window, never the downloaded image.
            // Uniform still fits each picture without cropping or distortion;
            // only resizing the window can move the description boundary.
            float windowHeight = _embedded ? _window.Root.ActualHeight : _window.Root.Height;
            if (_embedded && windowHeight <= 0f) windowHeight = _host.ActualHeight;
            float height = DescriptionMedia.GalleryHeight(windowHeight, embedded: _embedded);
            if (float.IsNaN(_galleryViewport.Height) || Math.Abs(_galleryViewport.Height - height) > 0.5f)
                _galleryViewport.Height = height;
        }
    }
}
