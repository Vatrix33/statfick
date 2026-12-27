# maptones.py: what the slots of the small scripted models and of the towns (GM4 step C7: maprelics.py, maprocks.py, mapground.py,
# mapbuildings.py, maptowns.py) look like where a region or a season changes them: the tones of the approved pictures, (lit, shadow). The
# game reads them as records (Assets/World/world/looks; the tests hold those to this table); build.py checks that each names a slot of
# those modules. A slot that isn't here keeps its builder's colour (COL) everywhere and all year.

# By the kind of land, as the towns' (GM4-71; mapplaces.LOOKS): timber and ruins.
LOOKS = dict(
    mountain=dict(log=("#96683f", "#624329"), log2=("#b08255", "#7a5537")),
    forest=dict(floor=("#7fb552", "#588a3f"), ruin1=("#c9ceb4", "#8b917a"), ruin2=("#adb596", "#737b62")),
    desert=dict(floor=("#d9bd7c", "#ad9058"), ruin1=("#f7ecd6", "#b99f7d"), ruin2=("#dfcaa4", "#a08560")),
    dark=dict(floor=("#75835a", "#515e40"), log=("#6f5a5c", "#483a40"), log2=("#8a7274", "#5b4a50"), ruin1=("#a9a5b5", "#6e6a80"), ruin2=("#8f8a9e", "#585369")))

# By the ground a region has: its stone, its plants, its sand and earth. The regions of each are in REGIONS.
GROUNDS = dict(
    alpine=dict(grass1=("#7fa95a", "#5a8248"), grass2=("#9cc06a", "#6f9450"), leaf=("#7fa95a", "#5a8248"), petal1=("#a488ee", "#7259bd"), petal2=("#f7f2ff", "#c3b8dc"), spike1=("#8f7de8", "#6353b0"), spike2=("#b9abf6", "#8c7ccc")),
    snow=dict(boulder1=("#c4c6cf", "#858a9c"), boulder2=("#afb2be", "#757a8e"), boulder3=("#8f93a4", "#5f6379"), bouldertop=("#ffffff", "#c3d4e6"), ledge=("#ffffff", "#c3d4e6"), stem=("#8d9a7c", "#626f62"), stem2=("#a0ab8a", "#6f7b6b"),
              swell=("#f5f9fd", "#c9d9ea"), gap=("#3f6f9c", "#2f527c"), crackfern1=("#ffffff", "#c3d4e6"), crackfern2=("#e3edf6", "#a9bdd4"), drift1=("#ffffff", "#c3d4e6")),
    hollow_tors=dict(boulder1=("#e6e2d6", "#aaa5a6"), boulder2=("#cfc9bd", "#918b91"), boulder3=("#b4aca6", "#77707c"), bouldertop=("#e6e2d6", "#aaa5a6"), grass1=("#8fa659", "#667c42"), grass2=("#acbd6c", "#7d8e4e"), leaf=("#8fa659", "#667c42")),
    starpit_plain=dict(glass1=("#5d6377", "#343849"), glass2=("#98a2b8", "#50566b"), spoil=("#b3694a", "#7a4038"), grass1=("#a3a84c", "#77793a"), grass2=("#bfbb5c", "#8d8844"), leaf=("#a3a84c", "#77793a")),
    warm_coasts=dict(grass1=("#8fb552", "#66893e"), grass2=("#b0c763", "#83994a"), leaf=("#8fb552", "#66893e")),
    verdant_reach=dict(bank=("#74b254", "#4f8d43")),
    mirrormere_basin=dict(dune=("#fae7b4", "#d6ab6c")),
    verdigris_jungle=dict(grass1=("#4f9a45", "#33733a"), grass2=("#6fb350", "#4a8840"), leaf=("#4f9a45", "#33733a"), reed1=("#7fae50", "#54803e")),
    gloamfen_marsh=dict(grass1=("#a3a860", "#6f7644"), grass2=("#b8b86c", "#82854c"), leaf=("#a3a860", "#6f7644"), reed1=("#a7a65c", "#6f7040"), reed2=("#c4bc74", "#89834e"), wild1=("#7f9a4c", "#566c3a"), wild2=("#97a955", "#6a7a41")),
    sands=dict(boulder1=("#dcbf8d", "#a07d5c"), boulder2=("#cbab7b", "#8d6b50"), boulder3=("#ab8a66", "#735645"), bouldertop=("#ecd6a4", "#b8956a"), spoil=("#fae9bb", "#d8b87c"), ledge=("#f2dca0", "#c9a466"), stem=("#d9bd6c", "#a5854a"), stem2=("#c7aa5e", "#937440"),
               growth1=("#fae9bb", "#d8b87c"), growth2=("#f2dca6", "#cda968"), wild1=("#d9bd6c", "#a5854a"), wild2=("#c7aa5e", "#937440"), barrow=("#e0ba78", "#ad8654"), turf=("#f2dca0", "#c9a466"), dry1=("#d9bd6c", "#a5854a"), dry2=("#c7aa5e", "#937440")),
    crimson_divide=dict(boulder1=("#dd9468", "#97553f"), boulder2=("#cb8058", "#844737"), boulder3=("#a9634a", "#69372f"), bouldertop=("#dd9468", "#97553f"), spoil=("#d98a66", "#a55a48"), ledge=("#d98a66", "#a55a48"), glass1=("#8c2a36", "#4b151f"), glass2=("#e2606c", "#8d2c3b"),
                        drift1=("#d98a66", "#a55a48"), growth1=("#d98a66", "#a55a48"), barrow=("#b9674c", "#86453a")),
    bloodstone_coast=dict(boulder1=("#b9705c", "#743c3a"), boulder2=("#a65f50", "#633234"), boulder3=("#884a45", "#4e282c"), bouldertop=("#b9705c", "#743c3a"), ledge=("#c97a5e", "#964f43"), stem=("#a88a5c", "#735a42"), stem2=("#b89a66", "#80674b"), drift1=("#c97a5e", "#964f43"),
                          pool1=("#8a2434", "#5e1626"), pool2=("#b8434c", "#84303a"), glint=("#f0a09a", "#c47672"), bank=("#a85843", "#7a3d36"), shore1=("#b9705c", "#743c3a"), shore2=("#a65f50", "#633234"), shoretop=("#c98270", "#7f4540")),
    ancient_battlefield=dict(boulder1=("#bdb6a4", "#7f776d"), boulder2=("#aaa293", "#6f6862"), boulder3=("#8b8379", "#5b5452"), bouldertop=("#bdb6a4", "#7f776d"), stem=("#a9b856", "#71813c"), stem2=("#c2bd62", "#8a8444"), drift1=("#bcb586", "#8d8561"),
                             grass1=("#a9b856", "#71813c"), grass2=("#c2bd62", "#8a8444"), leaf=("#a9b856", "#71813c")),
    cinder_isle=dict(boulder1=("#5f525a", "#3a3038"), boulder2=("#4c4048", "#2d252d"), boulder3=("#3b3138", "#241d25"), bouldertop=("#7f7682", "#544c5a"), spoil=("#837b88", "#5c5464"), stem=("#8a8468", "#5e5848"), stem2=("#9a9472", "#6a6450"), glass1=("#4a405b", "#241d2e"), glass2=("#ad9cc6", "#544767"),
                     pit1=("#7a7180", "#554c5c"), pit2=("#5c5360", "#403744"), pit3=("#463e4a", "#302934"), grass1=("#8a8468", "#5e5848"), grass2=("#9a9472", "#6a6450"), leaf=("#8a8468", "#5e5848")),
    duskpine_forest=dict(drift1=("#7c8e7d", "#55665a"), wild1=("#5f9455", "#3c6643"), wild2=("#76a35c", "#4c7449"), grass1=("#5f9455", "#3c6643"), grass2=("#76a35c", "#4c7449"), leaf=("#5f9455", "#3c6643")))
REGIONS = dict(alpine=("stoneveil-foothills", "high-stoneveil"), snow=("high-stoneveil", "stoneveil-summit"), hollow_tors=("hollow-tors",), starpit_plain=("starpit-plain",), warm_coasts=("sunward-coast", "low-city"),
               verdant_reach=("verdant-reach",), mirrormere_basin=("mirrormere-basin",), verdigris_jungle=("verdigris-jungle",), gloamfen_marsh=("gloamfen-marsh",), sands=("saffron-expanse", "deep-desert"), crimson_divide=("crimson-divide",),
               bloodstone_coast=("bloodstone-coast",), ancient_battlefield=("ancient-battlefield",), cinder_isle=("cinder-isle",), duskpine_forest=("duskpine-forest",))
LIKE = dict(crimson_divide="sands")        # its own tones over the other's

# Only some of a thing's places: every split ground of the Hollow Tors (the Stone Pavement's paler slabs) and one banner in two (GM4-89).
PAVEMENT = dict(boulder2=("#c9c3b8", "#8b858c"), bouldertop=("#efece2", "#b3aeae"))
BLUE = dict(flag1=("#4f7bbd", "#31508a"))

# The seasons, over the region's, where its land follows them (GM4-58, GM4-72); the fields in spring and autumn (GM4-104).
SEASONS = dict(
    spring=dict(wheat=("#7cc653", "#538f3e"), wheat2=("#94d864", "#639f46"), stubble=("#b98d5c", "#87613f"), sheaf=("#b98d5c", "#87613f"), crop=("#a6dd6a", "#6fa648"), crop2=("#c0ea85", "#83b557"), soil=("#a97f52", "#795838")),
    autumn=dict(grass1=("#a08a3e", "#73602e"), grass2=("#b9a04c", "#877136"), leaf=("#a08a3e", "#73602e"),
                wheat=("#d9b768", "#a68545"), wheat2=("#e3c67c", "#b09051"), stubble=("#c39c58", "#91703d"), sheaf=("#e9c65f", "#b88f3d"), crop=("#b9863f", "#85592c"), crop2=("#c99b4c", "#926a34"), soil=("#96704a", "#6a4c32")),
    winter=dict(shingle1=("#ffffff", "#b9cbe2"), shingle2=("#ffffff", "#c2d2e6"), hutroof=("#ffffff", "#b9cbe2"), hut2=("#c3cad6", "#8691a6"), stariron=("#f4f8fd", "#b4c6dd"), belldome=("#f6faff", "#aec2dc"), patina=("#fbfdff", "#b4c7df"), patina2=("#ffffff", "#bacbe1"), terrace=("#ffffff", "#c3d4e6"), shingle3=("#fbfdff", "#bfcfe4"), hutroof2=("#fbfdff", "#b4c6de"), hutroof3=("#ffffff", "#bccbe0"), stariron2=("#fbfdff", "#bccbe0"), stariron3=("#eef4fb", "#adc0da"), sodbank=("#eef3f8", "#b6c5d8"),
                floor=("#f4f8fd", "#bccce0"), ruintop=("#ffffff", "#c3d4e6"), wheat=("#f8fbff", "#c3d4e6"), wheat2=("#ffffff", "#c3d4e6"), sheaf=("#ffffff", "#c3d4e6"), stubble=("#edf4fb", "#bfd0e2"), crop=("#edf4fb", "#b9cbe2"), crop2=("#f4f8fd", "#bccce0"), herbs=("#edf4fb", "#b9cbe2"), soil=("#dfe9f4", "#b3c4d8"),
                bouldertop=("#ffffff", "#c3d4e6"), ledge=("#ffffff", "#c3d4e6"), spoil=("#fbfdff", "#c3d4e6"), stem=("#8d9a7c", "#626f62"), stem2=("#a0ab8a", "#6f7b6b"),
                grass1=("#b9c3cf", "#8d9aab"), grass2=("#ccd5de", "#9eabba"), leaf=("#b9c3cf", "#8d9aab"), bank=("#f5f9fd", "#c9d9ea"), shoretop=("#ffffff", "#c3d4e6"),
                drift1=("#ffffff", "#c3d4e6"), turf=("#fbfdff", "#c3d4e6"), blade1=("#8d9a7c", "#626f62"), blade2=("#a0ab8a", "#6f7b6b"), wild1=("#8d9a7c", "#626f62"), wild2=("#a0ab8a", "#6f7b6b"), dry1=("#8d9a7c", "#626f62"), dry2=("#a0ab8a", "#6f7b6b")))
