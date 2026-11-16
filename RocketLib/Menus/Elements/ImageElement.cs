using System;
using UnityEngine;

namespace RocketLib.Menus.Elements
{
    /// <summary>
    /// A LayoutElement that displays game textures using Broforce's SpriteSM system
    /// </summary>
    public class ImageElement : LayoutElement
    {
        public enum ImageScaleMode
        {
            None,
            Stretch,
            Fit,
            Fill
        }

        private GameObject spriteGO;
        private SpriteSM spriteSM;
        private MeshRenderer meshRenderer;
        private Material _material;

        private Material _imageMaterial;

        public Material ImageMaterial
        {
            get => _imageMaterial;
            set
            {
                _imageMaterial = value;
                if (spriteSM != null)
                {
                    UpdateSpriteSM();
                }
            }
        }

        private Texture2D _texture;

        public Texture2D Texture
        {
            get => _texture;
            set
            {
                _texture = value;
                if (spriteSM != null)
                {
                    UpdateSpriteSM();
                }
            }
        }

        public ImageScaleMode ScaleMode { get; set; } = ImageScaleMode.Fit;

        private Color _tint = Color.white;

        public Color Tint
        {
            get => _tint;
            set
            {
                _tint = value;
                UpdateTint();
            }
        }

        public int PixelsPerUnit { get; set; } = 1;

        public Vector2? LowerLeftPixel { get; set; }

        public Vector2? PixelDimensions { get; set; }

        public Vector2? SpriteOffset { get; set; }

        public ImageElement(string name) : base(name)
        {
            IsFocusable = false;
        }

        public override void Render()
        {
            try
            {
                if (gameObject == null)
                {
                    gameObject = new GameObject(Name);
                    if (menuTransform != null)
                    {
                        gameObject.transform.SetParentAndResetScale(menuTransform);
                    }
                }

                // Handle visibility for existing GameObject
                if (gameObject != null)
                {
                    if (!IsVisible)
                    {
                        // Hide the GameObject when not visible
                        gameObject.SetActive(false);
                        return;
                    }

                    gameObject.transform.position = ActualPosition;

                    if (spriteGO == null)
                    {
                        try
                        {
                            // Create GameObject with proper components following HighlightFactory pattern
                            spriteGO = new GameObject("SpriteSM", new Type[]
                            {
                                typeof(MeshRenderer),
                                typeof(MeshFilter),
                                typeof(SpriteSM)
                            });
                            spriteGO.transform.SetParentAndResetScale(gameObject.transform, Vector3.zero);

                            spriteSM = spriteGO.GetComponent<SpriteSM>();
                            meshRenderer = spriteGO.GetComponent<MeshRenderer>();

                            if (meshRenderer != null)
                            {
                                meshRenderer.sortingOrder = 100;
                            }

                            // Configure SpriteSM with default values
                            if (spriteSM != null)
                            {
                                spriteSM.plane = SpriteBase.SPRITE_PLANE.XY;
                                spriteSM.anchor = SpriteBase.ANCHOR_METHOD.MIDDLE_CENTER;
                                spriteSM.offset = Vector3.zero;
                            }

                            UpdateSpriteSM();
                        }
                        catch (Exception)
                        {
                        }
                    }

                    // Ensure GameObject is active when visible
                    gameObject.SetActive(true);
                }
            }
            catch (Exception)
            {
            }
        }

        private void UpdateSpriteSM()
        {
            if (spriteSM == null || meshRenderer == null)
            {
                return;
            }

            Texture2D texture = null;

            // Set material
            if (_imageMaterial != null)
            {
                meshRenderer.material = _imageMaterial;
                DestroyOwnedMaterial();
                texture = _imageMaterial.mainTexture as Texture2D;
            }
            else if (_texture != null)
            {
                // Create material if needed
                if (_material == null)
                {
                    // Use default shader for sprites
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader == null)
                    {
                        shader = Shader.Find("Unlit/Texture");
                    }
                    if (shader == null)
                    {
                        shader = meshRenderer.sharedMaterial?.shader;
                    }

                    if (shader != null)
                    {
                        _material = new Material(shader);
                    }
                }

                if (_material != null)
                {
                    _material.mainTexture = _texture;
                    meshRenderer.material = _material;
                    texture = _texture;
                }
            }

            if (texture != null)
            {
                // CalcUVs converts pixel coordinates through the sprite's own texture field
                spriteSM.SetFieldValue("texture", texture);
                ApplySpriteGeometry(texture);
            }

            UpdateTint();
        }

        private void DestroyOwnedMaterial()
        {
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }
        }

        private Texture2D DisplayedTexture => _imageMaterial != null ? _imageMaterial.mainTexture as Texture2D : _texture;

        private void UpdateTint()
        {
            if (spriteSM != null)
            {
                spriteSM.SetColor(_tint);
            }
        }

        private void ApplySpriteGeometry(Texture2D texture)
        {
            if (spriteSM == null || texture == null)
            {
                return;
            }

            // Use actual pixel dimensions (may be a single frame) for scaling
            Vector2 actualPixelDimensions = PixelDimensions ?? new Vector2(texture.width, texture.height);
            float textureWidth = actualPixelDimensions.x / (float)PixelsPerUnit;
            float textureHeight = actualPixelDimensions.y / (float)PixelsPerUnit;

            if (textureWidth <= 0 || textureHeight <= 0)
            {
                return;
            }

            spriteSM.lowerLeftPixel = LowerLeftPixel ?? new Vector2(0, texture.height);
            spriteSM.pixelDimensions = actualPixelDimensions;
            spriteSM.offset = SpriteOffset ?? new Vector2(0, 0);
            spriteSM.CalcUVs();
            spriteSM.UpdateUVs();

            float targetWidth = ActualSize.x;
            float targetHeight = ActualSize.y;

            float newWidth = textureWidth;
            float newHeight = textureHeight;

            switch (ScaleMode)
            {
                case ImageScaleMode.Stretch:
                    newWidth = targetWidth;
                    newHeight = targetHeight;
                    break;

                case ImageScaleMode.Fit:
                    float fitScale = Mathf.Min(targetWidth / textureWidth, targetHeight / textureHeight);
                    newWidth = textureWidth * fitScale;
                    newHeight = textureHeight * fitScale;
                    break;

                case ImageScaleMode.Fill:
                    float fillScale = Mathf.Max(targetWidth / textureWidth, targetHeight / textureHeight);
                    newWidth = textureWidth * fillScale;
                    newHeight = textureHeight * fillScale;
                    break;

                case ImageScaleMode.None:
                    // Keep original size
                    break;
            }

            // SetSize bakes offset into the mesh vertices
            spriteSM.SetSize(newWidth, newHeight);
        }

        public override void UpdateLayout()
        {
            base.UpdateLayout();

            ApplySpriteGeometry(DisplayedTexture);
        }


        public override void Cleanup()
        {
            DestroyOwnedMaterial();

            if (spriteGO != null)
            {
                UnityEngine.Object.Destroy(spriteGO);
                spriteGO = null;
                spriteSM = null;
                meshRenderer = null;
            }

            base.Cleanup();
        }
    }
}
