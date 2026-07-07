# Nintendo-Mii-Library-Importer-For-Unity

Mii model importer for Unity ported from https://github.com/jaames/mii-assets.

Nintendo's Face Library is responsible for rendering Mii characters across numerous games and devices. This project's goal was to reverse-engineer it and provide utilities for extracting the assets that it uses.

This plugin will let you select the .dat by explorer and import the textures and meshes directly into Unity. Working on Unity 5.6.6. You can open the importer through VirtualPhenix/CTR/Tools menu in the toolbar.


Feel free to modify it and improve it as you like :)


At the moment, Face Library asset archives from Miitomo can still be downloaded from archive.org:
 - [`AFLResHigh.dat`](http://web.archive.org/web/20180502054513/http://download-cdn.miitomo.com/native/20180125111639/android/v2/asset_model_character_mii_AFLResHigh_dat.zip)
 - [`AFLResHigh_2_3.dat`](http://web.archive.org/web/20180502054513/http://download-cdn.miitomo.com/native/20180125111639/android/v2/asset_model_character_mii_AFLResHigh_2_3_dat.zip)


## Credits to the original authors:

Credits:
 - **Jaames** - Python implementation and texture/model data
 - **[Cholip](https://github.com/choiip)** - Python fixes
 - **[Kinnay](https://github.com/Kinnay)** - reverse-engineering resource archive format
