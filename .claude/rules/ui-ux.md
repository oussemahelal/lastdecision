# Unity Mobile UI/UX Standards

## 1. General Principles
- Design for mobile-first experiences.
- Prioritize simplicity and usability.
- Keep interfaces consistent across screens.
- Avoid unnecessary visual complexity.
- Provide clear feedback for user interactions.
- Minimize the number of steps required to complete common actions.

## 2. Responsive UI
- Support different screen resolutions and aspect ratios.
- Use Canvas Scaler appropriately.
- Configure anchors and pivots correctly.
- Support portrait and landscape orientations when required.
- Respect device safe areas.
- Consider notches, rounded corners, and navigation areas.
- Test on small phones and large tablets.
- Avoid hardcoded screen coordinates.

## 3. Touch Interactions
- Design buttons for comfortable touch interaction.
- Avoid excessively small clickable elements.
- Support multi-touch when required.
- Prevent accidental interactions between gameplay and UI.
- Provide visual feedback when buttons are pressed.
- Handle interrupted touch gestures gracefully.
- Never depend exclusively on mouse hover interactions.

## 4. UI Architecture
- Separate UI presentation from gameplay logic.
- Avoid putting business logic inside UI components.
- Use reusable UI components.
- Keep screen navigation centralized when appropriate.
- Use events for communication between UI and gameplay systems.
- Properly unsubscribe from events.
- Avoid unnecessary UI polling.

## 5. Navigation
- Provide predictable navigation between screens.
- Prevent duplicate screen instances.
- Handle Android back-button behavior appropriately.
- Handle navigation during loading operations.
- Prevent accidental repeated button submissions.
- Provide loading feedback for longer operations.

## 6. Visual Quality
- Maintain consistent typography.
- Use readable font sizes.
- Ensure sufficient contrast.
- Use consistent spacing and alignment.
- Avoid overcrowded screens.
- Use appropriate animations and transitions.
- Avoid excessive animation effects.
- Support different languages and text lengths when localization is required.

## 7. UI Performance
- Avoid unnecessary Canvas rebuilds.
- Separate frequently changing UI elements into appropriate Canvas hierarchies when profiling justifies it.
- Avoid excessive Layout Groups and Content Size Fitters in frequently updated interfaces.
- Reuse UI elements where appropriate.
- Avoid allocating unnecessary objects during UI updates.
- Use object pooling for dynamic lists when justified.

## 8. Accessibility
- Provide readable text.
- Use clear visual indicators.
- Avoid communicating important information through color alone.
- Support adjustable audio settings.
- Consider reduced motion where appropriate.
- Ensure important interactions are easy to discover.

## 9. Feedback and Game UX
- Provide feedback for successful and failed actions.
- Show clear loading states.
- Provide understandable error messages.
- Confirm destructive actions when appropriate.
- Make rewards and achievements visually understandable.
- Avoid unnecessary interruptions during gameplay.

## 10. UI Testing
- Test all supported resolutions.
- Test different aspect ratios.
- Test safe area behavior.
- Test touch interactions on real devices.
- Verify navigation and back-button behavior.
- Check UI performance during gameplay.
- Verify that UI remains functional after pause and resume.