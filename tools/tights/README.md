# The tights of the modest edition

These scripts dye the bare legs and feet of the cut clips (`NN.az`) into opaque matte tights. Size, number of frames
and outline stay as they are. All of it runs on this machine; no picture leaves it.

Folders come from the environment:

- `TIGHTS_CLIPS` the clips in use (their alpha pictures are taken over unchanged)
- `TIGHTS_FINE` the same clips with better JPEG quality, if there are any
- `TIGHTS_OUT` where the new clips go

Run everything from this folder, with the subfolders `model par par3 msk log out` in it.

1. `python segall.py 1 2 ...` and `python segall3.py 1 2 ...` ask a clothes model (SegFormer b2 clothes as `model/seg.onnx`,
   not part of this repository; see its licence before any use beyond this) where leg, shoe, arm and cloth are.
2. `python batch.py 4 17` makes the leg maps: the model's answer, the colours of this clip and this moment, and an average
   along the motion (`mask.py`), hands drawn by eye where they lie on the leg (`hands.py`, `hand9.json`, `fit9.py`),
   and corrections of single moments (`touch.py`; `gap23.py` and `shoes23.py` are the drawn lines of clip 23).
3. `MAUVE=1 python write.py 4 17` dyes and writes the clip (`render.py`; the colour is `FAB`, a deep mauve; without
   `MAUVE` it is the petrol the checks look for). `python final.py 4 petrol 17` writes both in one go,
   `python part.py petrol 17 40 60` writes only some frames of a finished clip again. Small see-through spots inside the leg
   become solid. In clips 14, 17 and 32 the pale rest of the old background in the narrow gap between the thighs becomes
   transparent (`GAP` in `write.py`). Nothing else in the alpha changes. `SLIVER` in the same file covers the thin slits
   between the sandal straps of clip 20 by colour. `STRAP` gives the blurred ankle
   strap of the lifted foot in clip 32 its lilac back. `HEM` lists the frames in which a thin line of
   shadowed skin showed right under the skirt; `hem.py` finds the hem line there and covers it in the shadow tone of the cloth.
4. `python check.py 1 17` compares old and new: frames, sizes, alpha, bare skin, hands, flicker, colour.
   `python check2.py folder 1 17` looks for cloth on hands and bare skin at the hem, `python check3.py folder 1 17` for bare
   skin on the feet. `python check4.py petrol folder 1 17` proves that the mauve clip covers exactly what the petrol one
   covers, `python check5.py 1 17` lists where the dye leaves bare what the leg map calls leg. `worst.py`, `feet.py` and `zz.py` show those places before and after, enlarged. Look at them: the numbers
   also list cream plaid, soles and slipper ears.
