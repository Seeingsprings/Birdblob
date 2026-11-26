# Bird.exe animation assets

Original AI-assisted character designs are preserved in ../birds, including the approved thick-neck tall heron. These sheets are programmatically authored pixel animation derived from those designs: head/neck layer movement, nearest-neighbor deformation, pixel eyelid and foot animation, and wing poses. They are not independent hand-painted frames.

Every frame is 96 × 96 RGBA, uses binary transparency and at most 18 opaque colors. The anchor is (48, 86). Grounded feet reach row 85; hop/takeoff/flight frames can lift above it. Heron neck-extension frames lock rows 62–95 exactly. The super-extension Easter egg adds six logical pixels of neck height beyond the ordinary tall form, raising the crown from row 10 to row 4 without changing the head size, thick-neck design, lower body or feet. Its 11-frame extension, single-frame hold and reversed 11-frame retraction all fit inside the 96 × 96 canvas without clipping.

Manifest entries explicitly describe fps, loop, next and optional soundFrames. Files are project assets and may be redistributed with Bird.exe. No third-party character art was added.
