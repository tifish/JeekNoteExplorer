using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace JeekNoteExplorer;

internal static class Icons
{
    // All paths are designed as clean closed filled shapes on a 16x16 coordinate grid (zero external fonts/images).
    public static readonly StreamGeometry Search = StreamGeometry.Parse(
        "M6.75 1.5a5.25 5.25 0 1 0 3.17 9.43l3.3 3.3a.75.75 0 1 0 1.06-1.06l-3.3-3.3A5.25 5.25 0 0 0 6.75 1.5ZM3 6.75a3.75 3.75 0 1 1 7.5 0 3.75 3.75 0 0 1-7.5 0Z");

    public static readonly StreamGeometry Clear = StreamGeometry.Parse(
        "M3.72 3.72a.75.75 0 0 1 1.06 0L8 6.94l3.22-3.22a.75.75 0 1 1 1.06 1.06L9.06 8l3.22 3.22a.75.75 0 1 1-1.06 1.06L8 9.06l-3.22 3.22a.75.75 0 0 1-1.06-1.06L6.94 8 3.72 4.78a.75.75 0 0 1 0-1.06Z");

    public static readonly StreamGeometry Globe = StreamGeometry.Parse(
        "M8 1.25a6.75 6.75 0 1 0 0 13.5 6.75 6.75 0 0 0 0-13.5ZM2.85 7.25h1.95c.07-1.28.43-2.46.99-3.44A5.27 5.27 0 0 0 2.85 7.25Zm0 1.5a5.27 5.27 0 0 0 2.94 3.44c-.56-.98-.92-2.16-.99-3.44H2.85Zm3.45 0c.1 1.57.62 2.96 1.4 3.85.1.11.2.15.3.15s.2-.04.3-.15c.78-.89 1.3-2.28 1.4-3.85H6.3Zm3.4-1.5c-.1-1.57-.62-2.96-1.4-3.85a.39.39 0 0 0-.6 0c-.78.89-1.3 2.28-1.4 3.85H9.7Zm1.5 1.5c-.07 1.28-.43 2.46-.99 3.44a5.27 5.27 0 0 0 2.94-3.44H11.2Zm1.95-1.5a5.27 5.27 0 0 0-2.94-3.44c.56.98.92 2.16.99 3.44h1.95Z");

    public static readonly StreamGeometry FolderScope = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h12.5A1.75 1.75 0 0 0 16 11.75v-6A1.75 1.75 0 0 0 14.25 4H7.62L6.4 2.78A1 1 0 0 0 5.69 2.5H1.75ZM1.5 4.25c0-.14.11-.25.25-.25h3.94l1.22 1.22a.75.75 0 0 0 .53.22h6.81c.14 0 .25.11.25.25v6.06a.25.25 0 0 1-.25.25H1.75a.25.25 0 0 1-.25-.25v-7.5Z");

    public static readonly StreamGeometry ChevronRight = StreamGeometry.Parse(
        "M5.72 3.22a.75.75 0 0 1 1.06 0l4.25 4.25a.75.75 0 0 1 0 1.06l-4.25 4.25a.75.75 0 0 1-1.06-1.06L9.44 8 5.72 4.28a.75.75 0 0 1 0-1.06Z");

    public static readonly StreamGeometry ChevronDown = StreamGeometry.Parse(
        "M3.22 5.72a.75.75 0 0 1 1.06 0L8 9.44l3.72-3.72a.75.75 0 1 1 1.06 1.06l-4.25 4.25a.75.75 0 0 1-1.06 0L3.22 6.78a.75.75 0 0 1 0-1.06Z");

    public static readonly StreamGeometry FolderClosed = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h12.5A1.75 1.75 0 0 0 16 11.75V5.75A1.75 1.75 0 0 0 14.25 4H7.81L6.6 2.79a1 1 0 0 0-.71-.29H1.75Z");

    public static readonly StreamGeometry FolderOpen = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h11.6a1.75 1.75 0 0 0 1.67-1.23l1.15-3.75A1.5 1.5 0 0 0 14.74 6.5H14V5.75A1.75 1.75 0 0 0 12.25 4H7.56L6.35 2.79a1 1 0 0 0-.71-.29H1.75ZM1.5 4.25c0-.14.11-.25.25-.25h3.89l1.21 1.21a.75.75 0 0 0 .53.22h4.87c.14 0 .25.11.25.25V6.5H4.18a1.75 1.75 0 0 0-1.67 1.23L1.5 10.97V4.25Z");

    public static readonly StreamGeometry FolderLink = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h6.5a.75.75 0 0 0 0-1.5h-6.5a.25.25 0 0 1-.25-.25v-7.5c0-.14.11-.25.25-.25h3.94l1.22 1.22a.75.75 0 0 0 .53.22h6.81c.14 0 .25.11.25.25v1.56a.75.75 0 0 0 1.5 0V5.75A1.75 1.75 0 0 0 14.25 4H7.62L6.4 2.78A1 1 0 0 0 5.69 2.5H1.75ZM10.75 8.5a.75.75 0 0 0 0 1.5h2.19l-3.22 3.22a.75.75 0 1 0 1.06 1.06L14 11.06v2.19a.75.75 0 0 0 1.5 0v-4a.75.75 0 0 0-.75-.75h-4Z");

    public static readonly StreamGeometry FileMarkdown = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h12.5A1.75 1.75 0 0 0 16 11.75v-7.5A1.75 1.75 0 0 0 14.25 2.5H1.75ZM1.5 4.25c0-.14.11-.25.25-.25h12.5c.14 0 .25.11.25.25v7.5a.25.25 0 0 1-.25.25H1.75a.25.25 0 0 1-.25-.25v-7.5Zm1.75 6.25V5.5h1.3l1.45 1.9 1.45-1.9h1.3v5H7.45V7.7L6 9.55 4.55 7.7v2.8H3.25Zm8.5-5v2.75H10.2l2.15 2.35 2.15-2.35h-1.55V5.5h-1.2Z");

    public static readonly StreamGeometry FileText = StreamGeometry.Parse(
        "M3.75 1.5A1.75 1.75 0 0 0 2 3.25v9.5c0 .97.78 1.75 1.75 1.75h8.5A1.75 1.75 0 0 0 14 12.75V5.66a1.75 1.75 0 0 0-.51-1.24l-2.41-2.41a1.75 1.75 0 0 0-1.24-.51H3.75Zm-.25 1.75c0-.14.11-.25.25-.25H9v2.5c0 .69.56 1.25 1.25 1.25h2.25v6a.25.25 0 0 1-.25.25h-8.5a.25.25 0 0 1-.25-.25v-9.5Zm1.75 5a.65.65 0 0 0 0 1.3h5.5a.65.65 0 0 0 0-1.3h-5.5Zm0 2.3a.65.65 0 0 0 0 1.3h3.75a.65.65 0 0 0 0-1.3H5.25Z");

    public static readonly StreamGeometry FileCode = StreamGeometry.Parse(
        "M5.28 4.22a.75.75 0 0 1 0 1.06L2.56 8l2.72 2.72a.75.75 0 1 1-1.06 1.06L.97 8.53a.75.75 0 0 1 0-1.06l3.25-3.25a.75.75 0 0 1 1.06 0Zm5.44 0a.75.75 0 0 1 1.06 0l3.25 3.25a.75.75 0 0 1 0 1.06l-3.25 3.25a.75.75 0 1 1-1.06-1.06L13.44 8l-2.72-2.72a.75.75 0 0 1 0-1.06ZM9.48 2.78a.75.75 0 0 1 .5.94l-2.5 9a.75.75 0 0 1-1.44-.4l2.5-9a.75.75 0 0 1 .94-.54Z");

    public static readonly StreamGeometry FileImage = StreamGeometry.Parse(
        "M2.75 2A1.75 1.75 0 0 0 1 3.75v8.5C1 13.22 1.78 14 2.75 14h10.5A1.75 1.75 0 0 0 15 12.25v-8.5A1.75 1.75 0 0 0 13.25 2H2.75Zm-.25 1.75c0-.14.11-.25.25-.25h10.5c.14 0 .25.11.25.25v6.44l-2.72-2.72a1 1 0 0 0-1.41 0L6.5 10.34 5.19 9.03a1 1 0 0 0-1.41 0L2.5 10.31V3.75ZM6.5 6.5a1.25 1.25 0 1 1-2.5 0 1.25 1.25 0 0 1 2.5 0Z");

    public static readonly StreamGeometry FilePdf = StreamGeometry.Parse(
        "M3.75 1.5A1.75 1.75 0 0 0 2 3.25v9.5c0 .97.78 1.75 1.75 1.75h8.5A1.75 1.75 0 0 0 14 12.75V5.66a1.75 1.75 0 0 0-.51-1.24l-2.41-2.41a1.75 1.75 0 0 0-1.24-.51H3.75Zm-.25 1.75c0-.14.11-.25.25-.25H9v2.5c0 .69.56 1.25 1.25 1.25h2.25v6a.25.25 0 0 1-.25.25h-8.5a.25.25 0 0 1-.25-.25v-9.5ZM5.5 7.75h1.9c.95 0 1.6.56 1.6 1.42s-.65 1.43-1.6 1.43h-.7v1.15H5.5v-4Zm1.2 1.85h.62c.32 0 .53-.17.53-.43 0-.27-.21-.42-.53-.42H6.7v.85Z");

    public static readonly StreamGeometry FileGeneric = StreamGeometry.Parse(
        "M3.75 1.5A1.75 1.75 0 0 0 2 3.25v9.5c0 .97.78 1.75 1.75 1.75h8.5A1.75 1.75 0 0 0 14 12.75V5.66a1.75 1.75 0 0 0-.51-1.24l-2.41-2.41a1.75 1.75 0 0 0-1.24-.51H3.75Zm-.25 1.75c0-.14.11-.25.25-.25H9v2.5c0 .69.56 1.25 1.25 1.25h2.25v6a.25.25 0 0 1-.25.25h-8.5a.25.25 0 0 1-.25-.25v-9.5Z");

    public static readonly StreamGeometry Attachment = StreamGeometry.Parse(
        "M12.2 3.1a3.1 3.1 0 0 0-4.38 0L2.88 8.04a4.25 4.25 0 0 0 6.01 6.01l4.42-4.42a.75.75 0 0 0-1.06-1.06l-4.42 4.42a2.75 2.75 0 0 1-3.89-3.89l4.94-4.94a1.6 1.6 0 1 1 2.26 2.26L6.42 11.1a.6.6 0 1 1-.85-.85l3.78-3.78a.75.75 0 1 0-1.06-1.06L4.51 9.19a2.1 2.1 0 0 0 2.97 2.97l4.72-4.72a3.1 3.1 0 0 0 0-4.34Z");

    public static readonly StreamGeometry NewFile = StreamGeometry.Parse(
        "M3.75 1.5A1.75 1.75 0 0 0 2 3.25v9.5c0 .97.78 1.75 1.75 1.75h4.5a.75.75 0 0 0 0-1.5h-4.5a.25.25 0 0 1-.25-.25v-9.5c0-.14.11-.25.25-.25H8.5v2.5c0 .69.56 1.25 1.25 1.25h2.25v1.5a.75.75 0 0 0 1.5 0V5.66a1.75 1.75 0 0 0-.51-1.24l-2.41-2.41a1.75 1.75 0 0 0-1.24-.51H3.75ZM12.5 9.25a.75.75 0 0 0-1.5 0V11H9.25a.75.75 0 0 0 0 1.5H11v1.75a.75.75 0 0 0 1.5 0V12.5h1.75a.75.75 0 0 0 0-1.5H12.5V9.25Z");

    public static readonly StreamGeometry NewFolder = StreamGeometry.Parse(
        "M1.75 2.5A1.75 1.75 0 0 0 0 4.25v7.5C0 12.72.78 13.5 1.75 13.5h6.5a.75.75 0 0 0 0-1.5h-6.5a.25.25 0 0 1-.25-.25v-7.5c0-.14.11-.25.25-.25h3.94l1.22 1.22a.75.75 0 0 0 .53.22h6.81c.14 0 .25.11.25.25v2.06a.75.75 0 0 0 1.5 0V5.75A1.75 1.75 0 0 0 14.25 4H7.62L6.4 2.78A1 1 0 0 0 5.69 2.5H1.75ZM12.75 8.75a.75.75 0 0 0-1.5 0v1.75H9.5a.75.75 0 0 0 0 1.5h1.75v1.75a.75.75 0 0 0 1.5 0V12h1.75a.75.75 0 0 0 0-1.5h-1.75V8.75Z");

    public static readonly StreamGeometry Rename = StreamGeometry.Parse(
        "M11.65 1.85a1.75 1.75 0 0 1 2.48 2.48l-8.1 8.1a1.75 1.75 0 0 1-.79.46l-2.85.71a.75.75 0 0 1-.91-.91l.71-2.85c.08-.3.24-.57.46-.79l8-8.2Zm1.42 1.06a.25.25 0 0 0-.36 0L4.7 10.92a.25.25 0 0 0-.06.11l-.41 1.66 1.66-.41a.25.25 0 0 0 .11-.06l8.07-8.07a.25.25 0 0 0 0-.36l-1-1.0Z");

    public static readonly StreamGeometry Delete = StreamGeometry.Parse(
        "M6.5 1.75a.75.75 0 0 1 .75-.75h1.5a.75.75 0 0 1 .75.75V2.5h4a.75.75 0 0 1 0 1.5h-.82l-.74 9.02A1.75 1.75 0 0 1 10.2 14.5H5.8a1.75 1.75 0 0 1-1.74-1.48L3.32 4H2.5a.75.75 0 0 1 0-1.5h4v-.75ZM4.82 4l.72 8.9c.01.06.07.1.14.1h4.64c.07 0 .13-.04.14-.1L11.18 4H4.82ZM6.75 6a.75.75 0 0 1 .75.75v4.5a.75.75 0 0 1-1.5 0v-4.5A.75.75 0 0 1 6.75 6Zm2.5 0a.75.75 0 0 1 .75.75v4.5a.75.75 0 0 1-1.5 0v-4.5A.75.75 0 0 1 9.25 6Z");

    public static readonly StreamGeometry Refresh = StreamGeometry.Parse(
        "M13.25 2.5a.75.75 0 0 1 .75.75v3.5a.75.75 0 0 1-.75.75h-3.5a.75.75 0 0 1 0-1.5h1.9a4.75 4.75 0 1 0 1.07 3.85.75.75 0 1 1 1.48.24A6.25 6.25 0 1 1 12.5 4.65V3.25a.75.75 0 0 1 .75-.75Z");

    public static readonly StreamGeometry Reset = StreamGeometry.Parse(
        "M2.75 2.5a.75.75 0 0 0-.75.75v3.5c0 .41.34.75.75.75h3.5a.75.75 0 0 0 0-1.5h-1.9a4.75 4.75 0 1 1-1.07 3.85.75.75 0 1 0-1.48.24A6.25 6.25 0 1 0 3.5 4.65V3.25a.75.75 0 0 0-.75-.75Z");

    public static readonly StreamGeometry Settings = StreamGeometry.Parse(
        "M7.15 1.4a1 1 0 0 1 1.7 0l.65 1.05a5.5 5.5 0 0 1 1.24.51l1.2-.28a1 1 0 0 1 1.2 1.2l-.28 1.2c.22.39.4.8.51 1.24l1.05.65a1 1 0 0 1 0 1.7l-1.05.65a5.5 5.5 0 0 1-.51 1.24l.28 1.2a1 1 0 0 1-1.2 1.2l-1.2-.28a5.5 5.5 0 0 1-1.24.51l-.65 1.05a1 1 0 0 1-1.7 0l-.65-1.05a5.5 5.5 0 0 1-1.24-.51l-1.2.28a1 1 0 0 1-1.2-1.2l.28-1.2a5.5 5.5 0 0 1-.51-1.24l-1.05-.65a1 1 0 0 1 0-1.7l1.05-.65c.11-.44.29-.85.51-1.24l-.28-1.2a1 1 0 0 1 1.2-1.2l1.2.28c.39-.22.8-.4 1.24-.51l.65-1.05ZM8 5.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5Z");

    public static readonly StreamGeometry OpenExplorer = StreamGeometry.Parse(
        "M3.25 2.5A1.75 1.75 0 0 0 1.5 4.25v8.5c0 .97.78 1.75 1.75 1.75h8.5a1.75 1.75 0 0 0 1.75-1.75V9.5a.75.75 0 0 0-1.5 0v3.25a.25.25 0 0 1-.25.25h-8.5a.25.25 0 0 1-.25-.25v-8.5c0-.14.11-.25.25-.25H6.5a.75.75 0 0 0 0-1.5H3.25ZM9.5 1.5a.75.75 0 0 0 0 1.5h2.44L7.22 7.72a.75.75 0 1 0 1.06 1.06L13 4.06V6.5a.75.75 0 0 0 1.5 0v-4.25a.75.75 0 0 0-.75-.75H9.5Z");

    public static readonly StreamGeometry Copy = StreamGeometry.Parse(
        "M5.75 1.5A1.75 1.75 0 0 0 4 3.25v7.5c0 .97.78 1.75 1.75 1.75h6.5A1.75 1.75 0 0 0 14 10.75v-7.5A1.75 1.75 0 0 0 12.25 1.5h-6.5Zm-.25 1.75c0-.14.11-.25.25-.25h6.5c.14 0 .25.11.25.25v7.5a.25.25 0 0 1-.25.25h-6.5a.25.25 0 0 1-.25-.25v-7.5ZM2 5.25a.75.75 0 0 1 1.5 0v7.25c0 .28.22.5.5.5h6.25a.75.75 0 0 1 0 1.5H4A2 2 0 0 1 2 12.5V5.25Z");

    public static readonly StreamGeometry Cut = StreamGeometry.Parse(
        "M4.25 2A2.25 2.25 0 1 0 5.9 5.78L7.1 7.4l-1.2 1.62A2.25 2.25 0 1 0 7.12 10l1.13-1.52 3.85 5.18a.75.75 0 0 0 1.2-.9L9.19 7.22l4.11-5.53a.75.75 0 0 0-1.2-.9L8.25 5.97 7.12 4.45A2.25 2.25 0 0 0 4.25 2Zm0 1.5a.75.75 0 1 1 0 1.5.75.75 0 0 1 0-1.5Zm0 7.5a.75.75 0 1 1 0 1.5.75.75 0 0 1 0-1.5Z");

    public static readonly StreamGeometry Paste = StreamGeometry.Parse(
        "M6 1.5A1.5 1.5 0 0 0 4.5 3H3.75A1.75 1.75 0 0 0 2 4.75v8A1.75 1.75 0 0 0 3.75 14.5h8.5A1.75 1.75 0 0 0 14 12.75v-8A1.75 1.75 0 0 0 12.25 3h-.75A1.5 1.5 0 0 0 10 1.5H6Zm0 1.5h4v.5a.25.25 0 0 1-.25.25h-3.5A.25.25 0 0 1 6 3.5V3ZM3.75 4.5h.77c.16.44.58.75 1.08.75h4.8c.5 0 .92-.31 1.08-.75h.77c.14 0 .25.11.25.25v8a.25.25 0 0 1-.25.25h-8.5a.25.25 0 0 1-.25-.25v-8c0-.14.11-.25.25-.25Z");

    public static readonly StreamGeometry Keyboard = StreamGeometry.Parse(
        "M2.25 3.5A1.75 1.75 0 0 0 .5 5.25v5.5c0 .97.78 1.75 1.75 1.75h11.5a1.75 1.75 0 0 0 1.75-1.75v-5.5A1.75 1.75 0 0 0 13.75 3.5H2.25ZM2 5.25c0-.14.11-.25.25-.25h11.5c.14 0 .25.11.25.25v5.5a.25.25 0 0 1-.25.25H2.25A.25.25 0 0 1 2 10.75v-5.5ZM3.25 6.25h1.5v1.3h-1.5v-1.3Zm2.5 0h1.5v1.3h-1.5v-1.3Zm2.5 0h1.5v1.3h-1.5v-1.3Zm2.5 0h2v1.3h-2v-1.3Zm-7.5 2.4h2v1.3h-2v-1.3Zm2.9 0h3.7v1.3h-3.7v-1.3Zm4.6 0h2v1.3h-2v-1.3Z");

    public static readonly StreamGeometry Info = StreamGeometry.Parse(
        "M8 1.25a6.75 6.75 0 1 0 0 13.5 6.75 6.75 0 0 0 0-13.5ZM8 4.4a.95.95 0 1 1 0 1.9.95.95 0 0 1 0-1.9Zm-.75 3.1a.75.75 0 0 1 1.5 0v3.5a.75.75 0 0 1-1.5 0V7.5Z");

    public static readonly StreamGeometry Warning = StreamGeometry.Parse(
        "M6.7 2.26a1.5 1.5 0 0 1 2.6 0l5.45 9.54A1.5 1.5 0 0 1 13.45 14H2.55a1.5 1.5 0 0 1-1.3-2.2L6.7 2.26ZM8 5.25a.75.75 0 0 0-.75.75v3.25a.75.75 0 0 0 1.5 0V6A.75.75 0 0 0 8 5.25Zm0 6.85a.9.9 0 1 0 0-1.8.9.9 0 0 0 0 1.8Z");

    public static readonly StreamGeometry Error = StreamGeometry.Parse(
        "M8 1.25a6.75 6.75 0 1 0 0 13.5 6.75 6.75 0 0 0 0-13.5ZM5.72 5.72a.75.75 0 0 1 1.06 0L8 6.94l1.22-1.22a.75.75 0 1 1 1.06 1.06L9.06 8l1.22 1.22a.75.75 0 1 1-1.06 1.06L8 9.06l-1.22 1.22a.75.75 0 0 1-1.06-1.06L6.94 8 5.72 6.78a.75.75 0 0 1 0-1.06Z");

    public static readonly StreamGeometry Success = StreamGeometry.Parse(
        "M8 1.25a6.75 6.75 0 1 0 0 13.5 6.75 6.75 0 0 0 0-13.5Zm3.53 5.28-4 4a.75.75 0 0 1-1.06 0l-2-2a.75.75 0 1 1 1.06-1.06L7 8.94l3.47-3.47a.75.75 0 1 1 1.06 1.06Z");

    public static readonly StreamGeometry Update = StreamGeometry.Parse(
        "M8 1.5a.75.75 0 0 1 .75.75v6.44l2.22-2.22a.75.75 0 1 1 1.06 1.06l-3.5 3.5a.75.75 0 0 1-1.06 0l-3.5-3.5a.75.75 0 1 1 1.06-1.06l2.22 2.22V2.25A.75.75 0 0 1 8 1.5ZM2.5 11.75a.75.75 0 0 1 .75.75v.5h9.5v-.5a.75.75 0 0 1 1.5 0v.75c0 .69-.56 1.25-1.25 1.25H3c-.69 0-1.25-.56-1.25-1.25v-.75a.75.75 0 0 1 .75-.75Z");

    public static PathIcon Create(StreamGeometry geometry, double size = 14, string? foregroundKey = null)
    {
        var icon = new PathIcon
        {
            Data = geometry,
            Width = size,
            Height = size,
        };
        if (foregroundKey != null)
            icon[!PathIcon.ForegroundProperty] = new DynamicResourceExtension(foregroundKey);
        return icon;
    }

    public static (StreamGeometry Geometry, string BrushKey) DescribeDocument(Document doc, bool expanded)
    {
        if (doc is Folder folder)
        {
            if (folder.IsDirectoryLink)
                return (FolderLink, AppTheme.IconFolderLinkBrush);
            return (expanded ? FolderOpen : FolderClosed, AppTheme.IconFolderBrush);
        }

        return Path.GetExtension(doc.Name).ToLowerInvariant() switch
        {
            ".md" or ".markdown" or ".mdx" => (FileMarkdown, AppTheme.IconMarkdownBrush),
            ".txt" or ".log" or ".rtf" or ".csv" => (FileText, AppTheme.IconTextBrush),
            ".cs" or ".js" or ".ts" or ".tsx" or ".jsx" or ".py" or ".json" or ".xml"
                or ".yaml" or ".yml" or ".html" or ".htm" or ".css" or ".scss" or ".sql"
                or ".sh" or ".ps1" or ".cmd" or ".bat" or ".c" or ".cpp" or ".h" or ".hpp"
                or ".go" or ".rs" or ".java" or ".kt" or ".toml" or ".ini" or ".config"
                => (FileCode, AppTheme.IconCodeBrush),
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg" or ".bmp" or ".ico"
                => (FileImage, AppTheme.IconImageBrush),
            ".pdf" => (FilePdf, AppTheme.IconPdfBrush),
            _ => (FileGeneric, AppTheme.IconFileBrush),
        };
    }

    public static PathIcon ForDocument(Document doc, bool expanded, double size = 15)
    {
        var (geometry, brushKey) = DescribeDocument(doc, expanded);
        return Create(geometry, size, brushKey);
    }
}
