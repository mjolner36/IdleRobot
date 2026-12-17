# Animation Montage

The `AnimationMontage` runtime assembly uses Unity Playables. Its editor and tests live in separate editor-only assemblies. The optional [GAS bridge](../AnimationMontageGAS/Runtime/MontageAbility.cs) depends on this plugin and GameplayAbilitySystem. The runtime has no dependency on either GAS or a specific game.

## Authoring

1. Use **Assets → Create → Animation → Animation Montage**, then double-click the new asset. **Window → Animation → Animation Montage** also opens the editor.
2. Set **Preview** to a prefab with an Animator. Drag to orbit, scroll to zoom and double-click the preview to reset the camera. The preview uses a private copy of the prefab. The reference is editor-only.
3. Add a **Slot**, give it a unique name and assign a non-legacy clip. Each slot plays one clip from time zero. All slots share the same clock. Shorter clips hold their final pose until the longest clip ends.
4. Optionally set **Bone mask** to an Avatar Mask. For a transform rig, **Create mask from preview** builds paths relative to the Animator. Under **Edit shared mask**, choose **None**, enable the desired branches and use **Save mask**. Changes affect every asset using this mask. Use Unity's Avatar Mask Inspector for Humanoid body parts.
5. Add **Sections** at the playhead. The timeline orders them by time. Each section ends at the next section's start or the end of the longest clip. Set **Next** to sequential, a named section, itself to loop, or **End montage**. The interval before the first section plays when starting at the beginning. A loop runs until redirected or stopped.
6. Add optional **Notifies**. A marker belongs to the section beginning at its timestamp. Skipped intervals send no events. A loop sends markers on each visit.
7. Drag the ruler to scrub, drag a marker to move it, and hold **Shift** while dragging a marker to snap to frames. Frame stepping uses the first assigned clip's frame rate. **Space** toggles playback in the editor. The preview follows section links and samples poses at full weight without executing gameplay callbacks. **Save** writes the montage.

**Play Rate** scales timeline time. **Blend in** and **Blend out** are measured in game seconds, within the played duration. A natural ending fades back to the underlying animation. Stops and interruptions release the pose immediately.

## Runtime

Use one `MontagePlayer` per Animator. Create it on enable, call `Tick(Time.deltaTime)` in Update and `Dispose()` on disable. The Animator controller can continue playing underneath. The last track in the list has priority over earlier tracks for overlapping bones. Newer montages layer over older ones. Slot names are case-sensitive. Requesting any occupied slot interrupts the entire montage holding that slot. Use `IsSlotActive` before playing when you want to reject a conflict.

```csharp
var playback = player.Play(montage);
if (playback != null)
{
    playback.Notified += marker => Debug.Log(marker.Name);
    playback.Ended += reason => Debug.Log(reason);
}
```

`Play` returns null for an invalid request. Check `montage.ValidationError` for asset problems. An optional starting section can be passed to `Play`. Use `JumpToSection(name)` for an immediate jump or `SetNextSection(from, to)` to override a link for this playback only. An empty target restores sequential progression and `"$end"` terminates at the boundary. Changes leave the shared asset intact. A time-zero notify is sent on the first tick so listeners can subscribe after `Play`.

## Gameplay Ability System

Include `AnimationMontage.GAS`, implement `IMontageAvatar` on the ASC avatar and expose its player through `Montages`. Create **Gameplay → Abilities → Montage**, choose a montage and optionally a start section. Grant the ability through the ASC. A natural finish calls `EndAbility`. Interruption, manual stop or an avatar change cancels the activation. Cancelling through GAS stops that activation's instance. Override `OnMontageNotify` to handle named markers in a derived ability. An activation's playback is available from `Montages.FindByOwner(activation)`.
