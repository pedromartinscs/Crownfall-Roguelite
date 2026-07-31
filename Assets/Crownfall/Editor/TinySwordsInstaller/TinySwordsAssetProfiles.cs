using System;
using System.Collections.Generic;
using System.IO;

namespace Crownfall.Editor
{
    public readonly struct TinySwordsFrameRect
    {
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public string Name { get; }

        public TinySwordsFrameRect(int x, int y, int width, int height, string name)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Name = name;
        }
    }

    public readonly struct TinySwordsAssetProfile
    {
        public bool IsSheet { get; }
        public int FrameWidth { get; }
        public int FrameHeight { get; }
        public bool IsAnimation { get; }

        public TinySwordsAssetProfile(bool isSheet, int frameWidth, int frameHeight, bool isAnimation)
        {
            IsSheet = isSheet;
            FrameWidth = frameWidth;
            FrameHeight = frameHeight;
            IsAnimation = isAnimation;
        }

        public static TinySwordsAssetProfile Single => new TinySwordsAssetProfile(false, 0, 0, false);
        public static TinySwordsAssetProfile Grid(int width, int height, bool animation = true) =>
            new TinySwordsAssetProfile(true, width, height, animation);
    }

    public static class TinySwordsAssetProfiles
    {
        public static TinySwordsAssetProfile Classify(string relativePath, int width, int height)
        {
            string path = TinySwordsPaths.Normalize(relativePath);
            if (path.StartsWith("Units/", StringComparison.Ordinal))
            {
                if (path.EndsWith("/Arrow.png", StringComparison.Ordinal))
                {
                    return TinySwordsAssetProfile.Single;
                }

                return path.Contains("/Lancer/", StringComparison.Ordinal)
                    ? TinySwordsAssetProfile.Grid(320, 320)
                    : TinySwordsAssetProfile.Grid(192, 192);
            }

            if (path.StartsWith("Particle FX/", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(height, height);
            }

            if (path.Contains("/Tileset/Tilemap_color", StringComparison.Ordinal) ||
                path.EndsWith("/Tileset/Shadow.png", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(64, 64, false);
            }

            if (path.EndsWith("/Tileset/Water Foam.png", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(192, 192);
            }

            if (path.Contains("/Decorations/Bushes/", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(128, 128);
            }

            if (path.Contains("/Decorations/Rocks in the Water/", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(64, 64);
            }

            if (path.EndsWith("/Decorations/Rubber Duck/Rubber duck.png", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(32, 32);
            }

            if (path.EndsWith("_Highlight.png", StringComparison.Ordinal) ||
                path.Contains("/Resources/Meat/Sheep/", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(128, 128);
            }

            if (path.Contains("/Resources/Wood/Trees/Tree", StringComparison.Ordinal))
            {
                return TinySwordsAssetProfile.Grid(192, height);
            }

            return TinySwordsAssetProfile.Single;
        }

        public static IReadOnlyList<TinySwordsFrameRect> CalculateFrames(
            int textureWidth,
            int textureHeight,
            int frameWidth,
            int frameHeight,
            string baseName)
        {
            if (textureWidth <= 0 || textureHeight <= 0 || frameWidth <= 0 || frameHeight <= 0 ||
                textureWidth % frameWidth != 0 || textureHeight % frameHeight != 0)
            {
                throw new ArgumentException(
                    $"Texture {textureWidth}x{textureHeight} is not divisible by frame {frameWidth}x{frameHeight}.");
            }

            string safeName = SanitizeName(baseName);
            int columns = textureWidth / frameWidth;
            int rows = textureHeight / frameHeight;
            var frames = new List<TinySwordsFrameRect>(columns * rows);
            int index = 0;
            for (int row = 0; row < rows; row++)
            {
                int y = textureHeight - ((row + 1) * frameHeight);
                for (int column = 0; column < columns; column++)
                {
                    frames.Add(new TinySwordsFrameRect(
                        column * frameWidth,
                        y,
                        frameWidth,
                        frameHeight,
                        $"{safeName}_{index:000}"));
                    index++;
                }
            }

            return frames;
        }

        public static string SanitizeName(string value)
        {
            string name = Path.GetFileNameWithoutExtension(value ?? string.Empty);
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '_');
            }

            return name.Replace(' ', '_');
        }
    }
}
