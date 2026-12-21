using GBX.NET;
using GBX.NET.Engines.Game;
using GbxToolAPI;
using System.Diagnostics.CodeAnalysis;
using GameVersion = GbxToolAPI.GameVersion;

namespace Downgrader;

[ToolName("Downgrader")]
[ToolDescription("Downgrade a TM2 Stadium map to TMNF.")]
[ToolAuthors("LinuxCat")]
[ToolGitHub("LinUwUxCat/Downgrader")]
[ToolAssets("Downgrader")]
[ToolAssetsIgnoreIngame("BlockList")]
[ToolAssetsIgnoreIngame("Edits")]
public class DowngraderTool : ITool, IHasOutput<NodeFile<CGameCtnChallenge>>, IHasAssets, IConfigurable<DowngraderConfig> {

    private readonly CGameCtnChallenge map;

    private readonly string[] supportedCars = new string[] { "American", "SnowCar", "Rally", "SportCar", "CoastCar", "BayCar", "StadiumCar", "" };

    public BlockList? TMNF { get; private set; } // public will be useful on the web
    public EditsList? Edits { get; private set; }
    public DowngraderConfig Config { get; set; } = new();

    public DowngraderTool(CGameCtnChallenge map) {
        this.map = map;
    }

    public static string RemapAssetRoute(string route, bool isManiaPlanet) {
        return ""; // everything should stay the same
    }

    public async ValueTask LoadAssetsAsync() {
        TMNF = await AssetsManager<DowngraderTool>.GetFromYmlAsync<BlockList>(Path.Combine("BlockList", "TMNF.yml"));
        Edits = await AssetsManager<DowngraderTool>.GetFromYmlAsync<EditsList>(Path.Combine("Edits", "Edits.yml"));
    }

    public NodeFile<CGameCtnChallenge> Produce() {

        /* checks */
        if (!GameVersion.IsManiaPlanet(map)) throw new("Only Maniaplanet maps are supported!");
        if (map.Collection != "Stadium") throw new("Only TM2 Stadium maps are supported!");
        if (map.PlayerModel is not null && !supportedCars.Contains(map.PlayerModel.Id)) throw new("The provided car isn't supported!");
        if (TMNF is null) throw new("TMNF.yml has not been retrieved in time!");

        /* Removing: */

        //Author stuff
        map.RemoveChunk<CGameCtnChallenge.HeaderChunk03043008>(); //Remove "author" header chunk
        map.RemoveChunk<CGameCtnChallenge.Chunk03043042>(); //Remove "author" body chunk
        map.AuthorExtraInfo = null;
        map.AuthorNickname = null;
        map.AuthorVersion = 0;
        map.AuthorZone = null;
        //BakedBlocks stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043048>();
        //Bot Path stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043053>();
        //Title info stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043051>();
        //CarMarksBuffer
        map.RemoveChunk<CGameCtnChallenge.Chunk0304303E>();
        //Clip stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043049>();
        //Time stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043056>();
        //Deco stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk03043052>();
        if (map.Decoration is not null) {
            string mood = map.Decoration.Id;
            if (mood.Contains("Night")) mood = "Night";
            if (mood.Contains("Sunset")) mood = "Sunset";
            if (mood.Contains("Day")) mood = "Day";
            if (mood.Contains("Sunrise")) mood = "Sunrise";
            map.Decoration = map.Decoration with { Id = mood };
        }

        //EmbeddedData
        map.RemoveChunk<CGameCtnChallenge.Chunk03043054>();
        //Genealogies
        map.RemoveChunk<CGameCtnChallenge.Chunk03043043>();
        //LightMap stuff
        map.RemoveChunk<CGameCtnChallenge.Chunk0304303D>();
        //mapstyle
        map.MapStyle = null;
        map.MapType = null;
        //CP
        map.NbCheckpoints = 0;
        //ObjectiveText
        map.RemoveChunk<CGameCtnChallenge.Chunk0304304B>();
        //Offzone
        map.RemoveChunk<CGameCtnChallenge.Chunk03043050>();
        //Metadata
        map.RemoveChunk<CGameCtnChallenge.Chunk03043044>();
        //AnchoredObjects
        map.RemoveChunk<CGameCtnChallenge.Chunk03043040>();
        //Random useless chunks
        map.RemoveChunk<CGameCtnChallenge.Chunk03043034>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043036>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043038>();
        map.RemoveChunk<CGameCtnChallenge.Chunk0304304F>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043055>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043057>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043058>();
        map.RemoveChunk<CGameCtnChallenge.Chunk03043059>();
        //ChallengeParameters
        if (map.ChallengeParameters is not null) {
            map.ChallengeParameters.RemoveChunk<CGameCtnChallengeParameters.Chunk0305B00A>();
            map.ChallengeParameters.RemoveChunk<CGameCtnChallengeParameters.Chunk0305B00D>();
            map.ChallengeParameters.RemoveChunk<CGameCtnChallengeParameters.Chunk0305B00E>();
        }

        /* adding : */

        //Checkpoints
        map.CreateChunk<CGameCtnChallenge.Chunk03043017>(); //add "checkpoints"
        //Mediatracker
        map.CreateChunk<CGameCtnChallenge.Chunk03043021>(); //Add "legacy mediatracker"
        //Play mode
        map.CreateChunk<CGameCtnChallenge.Chunk0304301C>(); //Add "play mode"
        //Collection
        map.MapInfo = map.MapInfo with { Collection = new Id("Stadium") };

        //Header chunks versions
        var x2 = map.GetChunk<CGameCtnChallenge.HeaderChunk03043002>();
        if (x2 is not null) {
            x2.Version = 11;
        }

        var x3 = map.GetChunk<CGameCtnChallenge.HeaderChunk03043003>();
        if (x3 is not null) {
            x3.Version = 5;
        }

        //Swap out block chunk
        map.RemoveChunk<CGameCtnChallenge.Chunk0304301F>();
        map.CreateChunk<CGameCtnChallenge.Chunk03043013>();
        //Map size
        map.Size = new Int3(32, 32, 32);

        //Blocks
        if (map.Blocks == null) map.Blocks = new NodeRefList<CGameCtnBlock>();
        else map.Blocks = DowngradeBlockList(map.Blocks);

        //Mediatracker
        map.ClipIntro = DowngradeClip(map.ClipIntro);
        map.ClipGroupInGame = DowngradeClipGroup(map.ClipGroupInGame);
        map.ClipGroupEndRace = DowngradeClipGroup(map.ClipGroupEndRace);

        map.MapName = "[D]" + map.MapName;

        return new(map, map.MapName + ".Challenge.Gbx", false) {
            WriteSettings = new() { PackDescVersion = 2 }
        };
    }

    [return: NotNullIfNotNull(nameof(clip))]
    private CGameCtnMediaClip? DowngradeClip(CGameCtnMediaClip? clip) {
        if (clip is null || Config.RemoveMediatracker) return null;

        clip.RemoveChunk<CGameCtnMediaClip.Chunk0307900D>();
        clip.CreateChunk<CGameCtnMediaClip.Chunk03079004>();
        clip.CreateChunk<CGameCtnMediaClip.Chunk03079005>();
        clip.CreateChunk<CGameCtnMediaClip.Chunk03079007>();

        foreach (var track in clip.Tracks) {
            track.RemoveChunk<CGameCtnMediaTrack.Chunk03078005>();
            track.CreateChunk<CGameCtnMediaTrack.Chunk03078004>();

            var newBlocks = new NodeRefList<CGameCtnMediaBlock>();

            foreach (var block in track.Blocks) {
                //MediaBlockDOF -> MediaBlockFxBlurDepth
                if (block is CGameCtnMediaBlockDOF dof) {
                    CGameCtnMediaBlockFxBlurDepth fxBlurDepth = new();
                    fxBlurDepth.CreateChunk<CGameCtnMediaBlockFxBlurDepth.Chunk03081001>();
                    var newKeys = new List<CGameCtnMediaBlockFxBlurDepth.Key>();
                    if (dof.Keys is not null) {
                        foreach (var key in dof.Keys) {
                            CGameCtnMediaBlockFxBlurDepth.Key newKey = new() {
                                Time = key.Time,
                                ForceFocus = true,
                                FocusZ = key.ZFocus,
                                LensSize = key.LensSize
                            };
                            newKeys.Add(newKey);
                        }
                    }
                    fxBlurDepth.Keys = newKeys;
                    newBlocks.Add(fxBlurDepth);
                    continue;
                }

                //Ignore all new blocks
                //Note : BloomHdr is not FxBloom - dunno if it could be converted like DOF -> FxBlurDepth
                if (!MediaBlocks.TMNF.Contains(block.GetType())) continue;

                //Downgrade compatible blocks
                switch (block) {
                    case CGameCtnMediaBlockCameraPath cameraPath:
                        cameraPath.RemoveChunk<CGameCtnMediaBlockCameraPath.Chunk030A1003>();
                        cameraPath.CreateChunk<CGameCtnMediaBlockCameraPath.Chunk030A1002>();
                        break;

                    case CGameCtnMediaBlockCameraCustom cameraCustom:
                        cameraCustom.RemoveChunk<CGameCtnMediaBlockCameraCustom.Chunk030A2006>();
                        cameraCustom.CreateChunk<CGameCtnMediaBlockCameraCustom.Chunk030A2005>();
                        break;

                    case CGameCtnMediaBlockCameraGame cameraGame:
                        var chunk007 = cameraGame.GetChunk<CGameCtnMediaBlockCameraGame.Chunk03084007>();
                        cameraGame.RemoveChunk<CGameCtnMediaBlockCameraGame.Chunk03084007>();
                        cameraGame.CreateChunk<CGameCtnMediaBlockCameraGame.Chunk03084003>();
                        if (cameraGame.GameCamOld is not null) {
                            cameraGame.GameCamId = cameraGame.GameCamOld switch {
                                CGameCtnMediaBlockCameraGame.EGameCamOld.Internal => "Internal",
                                CGameCtnMediaBlockCameraGame.EGameCamOld.Behind => "Behind",
                                _ => "<Default>",
                            };
                        }
                        if (chunk007 is { Version: >= 2 }) {
                            cameraGame.GameCamId = cameraGame.GameCam switch {
                                CGameCtnMediaBlockCameraGame.EGameCam.Internal => "Internal",
                                CGameCtnMediaBlockCameraGame.EGameCam.External => "Behind",
                                _ => "<Default>",
                            };
                        }
                        break;

                    case CGameCtnMediaBlockSound sound:
                        var soundChunk003 = sound.GetChunk<CGameCtnMediaBlockSound.Chunk030A7003>();
                        if (soundChunk003 is not null) {
                            soundChunk003.Version = 0;
                        }
                        break;

                    case CGameCtnMediaBlockGhost:
                        //Ignore for now.
                        continue;
                }

                newBlocks.Add(block);
            }
            track.Blocks = newBlocks;
        }
        return clip;
    }

    private static CGameCtnMediaClipGroup.Trigger DowngradeTrigger(CGameCtnMediaClipGroup.Trigger trigger) {
        if (trigger.Coords is null) return trigger;

        List<Int3> newCoords = new();

        for (int i = 0; i < trigger.Coords.Count; i++) {
            Int3 newCoord = new(trigger.Coords[i].X / 3, trigger.Coords[i].Y - 8, trigger.Coords[i].Z / 3);
            if (newCoord.Y < 0) continue;
            newCoords.Add(newCoord);
        }

        trigger.Coords = newCoords;
        return trigger;
    }

    private CGameCtnMediaClipGroup? DowngradeClipGroup(CGameCtnMediaClipGroup? clipGroup) {
        if (clipGroup is null || Config.RemoveMediatracker) return null;
        for (int i = 0; i < clipGroup.Clips.Count; ++i) {
            clipGroup.Clips[i] = new CGameCtnMediaClipGroup.ClipTrigger(DowngradeClip(clipGroup.Clips[i].Clip), DowngradeTrigger(clipGroup.Clips[i].Trigger));
        }
        return clipGroup;
    }

    private CGameCtnBlock? DowngradeBlock(CGameCtnBlock initialBlock) {
        if (TMNF is null) throw new("TMNF.yml has not been retrieved in time!");
        if (Edits is null) throw new("Edits.yml has not been retrieved in time!");
        Int3 Offset = new(0, -8, 0); //TM2 maps are, by default, 8 blocks higher than TMNF's
        int minimumHeight = 1;
        //If there is specific edits to be made, we do them
        if (Edits.Edits.TryGetValue(initialBlock.Name, out Block? value)) {
            Offset = value.IntOffset;
            minimumHeight = value.MinimumHeight;
            string newName = value.ReplaceWith;
            if (newName != "") initialBlock.Name = newName;
        } else { //If not, we check if the block is known
            if (!TMNF.Blocks.Contains(initialBlock.Name)) return null; //Ignore all non-TMNF blocks
        }

        initialBlock.Flags &= ~(1 << 17 | 1 << 21);     // Some TM2-only behaviors
        initialBlock.WaypointSpecialProperty = null;    //

        initialBlock.Coord += Offset; //Apply offset
        if (initialBlock.Coord.X < 0 || initialBlock.Coord.X > 31 || initialBlock.Coord.Z < 0 || initialBlock.Coord.Z > 31) return null;
        if (initialBlock.Coord.Y < minimumHeight || initialBlock.Coord.Y >= 32) return null;
        if (initialBlock.Skin is not null) {
            initialBlock.Skin.Text = "";
        }
        return initialBlock;
    }

    private NodeRefList<CGameCtnBlock> DowngradeBlockList(NodeRefList<CGameCtnBlock> initialBlocks) {
        var newBlockList = new NodeRefList<CGameCtnBlock>();
        foreach (var block in initialBlocks) {
            CGameCtnBlock? newBlock = DowngradeBlock(block);
            if (newBlock is not null) newBlockList.Add(newBlock);
        }
        return newBlockList;
    }
}
