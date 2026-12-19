using UnityEngine;
using UnityEngine.Rendering;

namespace FamilyPortrait.Environment
{
    // Capture only the world as Adam approaches an open threshold. URP supplies
    // its existing colour buffer before overlay UI. No readback or second camera.
    internal sealed class RoomSlide
    {
        private readonly Camera view;
        private RenderTexture image;
        private RoomSlideImage sheet;
        private bool listening;
        private int capturedAt = -1;
        private Vector2 axis, departure;
        private readonly Transform actor;

        internal RoomSlide(Camera view, Transform actor)
        {
            this.view = view;
            this.actor = actor;
        }

        internal void Watch(bool near)
        {
            if (near == listening) return;
            if (near)
            {
                if (!sheet)
                {
                    var canvas = new GameObject("Room handoff", typeof(RectTransform), typeof(Canvas));
                    canvas.transform.SetParent(view.transform, false);
                    var layer = canvas.GetComponent<Canvas>();
                    layer.renderMode = RenderMode.ScreenSpaceOverlay;
                    layer.sortingOrder = short.MinValue + 1;
                    sheet = new GameObject("Departing room", typeof(RectTransform), typeof(RoomSlideImage))
                        .GetComponent<RoomSlideImage>();
                    sheet.rectTransform.SetParent(canvas.transform, false);
                    sheet.rectTransform.sizeDelta = Vector2.zero;
                    sheet.rectTransform.anchoredPosition = Vector2.zero;
                    sheet.raycastTarget = false;
                    sheet.enabled = false;
                }
                float scale = Mathf.Min(1f, Mathf.Min(1920f / view.pixelWidth, 1080f / view.pixelHeight));
                int width = Mathf.Max(1, Mathf.RoundToInt(view.pixelWidth * scale));
                int height = Mathf.Max(1, Mathf.RoundToInt(view.pixelHeight * scale));
                if (!image || image.width != width || image.height != height)
                {
                    ReleaseImage();
                    image = new RenderTexture(width, height, 0,
                        SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)
                            ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.Default)
                        { name = "Last room frame", wrapMode = TextureWrapMode.Clamp };
                    sheet.texture = image;
                }
                CameraCaptureBridge.AddCaptureAction(view, Capture);
            }
            else
                CameraCaptureBridge.RemoveCaptureAction(view, Capture);
            listening = near;
        }

        private void Capture(RenderTargetIdentifier source, CommandBuffer commands)
        {
            commands.Blit(source, image);
            departure = actor ? (Vector2)view.WorldToViewportPoint(actor.position + Vector3.up * .86f)
                : new Vector2(.5f, .5f);
            capturedAt = Time.frameCount;
        }

        internal void Begin(Vector2 direction)
        {
            Watch(false);
            axis = direction;
            if (sheet)
            {
                sheet.Direction = direction;
                sheet.rectTransform.anchorMin = Vector2.zero;
                sheet.rectTransform.anchorMax = Vector2.one;
                sheet.uvRect = new Rect(0f, 0f, 1f, 1f);
                sheet.enabled = capturedAt >= 0 && Time.frameCount - capturedAt <= 2 &&
                    image && image.IsCreated() && Mathf.Abs((float)image.width / image.height - view.aspect) < .02f;
            }
            capturedAt = -1;
        }

        internal Vector2 Shift(float fraction, Vector2 arrival)
        {
            if (!sheet || !sheet.enabled) return axis * .07f * (1f - fraction);
            // Match Adam across the seam. A full-screen push would briefly show
            // two copies of him, one on either side of the door.
            float span = Mathf.Clamp01(Vector2.Dot(departure - arrival, axis));
            Vector2 offset = -axis * fraction;
            Vector2 min = Vector2.Max(Vector2.zero, offset);
            Vector2 max = Vector2.Min(Vector2.one, Vector2.one + offset);
            sheet.rectTransform.anchorMin = min;
            sheet.rectTransform.anchorMax = max;
            sheet.uvRect = new Rect(min - offset * span, max - min);
            if (fraction >= 1f) sheet.enabled = false;
            // Hold the cross-axis position through the splice, then release
            // it smoothly into the new view (different pitch or door height).
            Vector2 across = new(-axis.y, axis.x);
            float cross = Vector2.Dot(departure - arrival, across);
            float release = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, 1f, fraction));
            return axis * (1f - fraction) * span + across * (cross * (1f - release));
        }

        private void ReleaseImage()
        {
            if (!image) return;
            image.Release();
            Object.Destroy(image);
            capturedAt = -1;
        }

        internal void Dispose()
        {
            Watch(false);
            if (sheet) Object.Destroy(sheet.transform.parent.gameObject);
            ReleaseImage();
        }
    }
}
