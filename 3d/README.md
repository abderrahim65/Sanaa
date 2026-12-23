# 3D assets

This folder follows the Blender -> GLB -> `model-viewer` workflow.

- `blender/`: `.blend` sources and `generate_demo_assets.py`.
- `renders/`: WebP poster renders.
- `frontend/public/models/`: GLB files served to the Angular viewer.
- `frontend/public/images/`: WebP images shown before opening 3D.

Regenerate all three demonstration assets from the repository root with:

```bash
blender --background --python 3d/blender/generate_demo_assets.py
```

The script creates a 60 × 40 × 45 cm side table, an 80 × 20 × 60 cm wall shelf, and a
35 × 35 × 75 cm stool. These are indicative visual mockups, not engineering drawings; the
catalogue and quote remain authoritative for dimensions and materials. The GLBs and
matching posters are procedural assets created by the SANAA team. Confirm distribution
rights with the team before external publication.

The exported models are intended to remain below 3 MB each. Verify output size after
regeneration and keep the Blender sources with the exported assets.
