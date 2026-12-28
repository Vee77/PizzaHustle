# Known issues and limits
- No Mac here: iPhone builds must go through the cloud Mac and TestFlight route (needs a new app record and the Apple secrets the user enters themselves).
- Unity has iOS, Windows and Web modules; the Android module is not installed (Android is later).
- Art is the main risk: realistic food and a kitchen need modelled assets; code alone will look placeholder.
- No gloved hands yet; dough balls, mozzarella and pan food are simple shapes.
- Phone performance is untested (dough texture repaints on the CPU).
- The order count is not saved between launches; no pay until the whole pizza can be made.
- Food still reads as computer-made next to the user's photo-style pictures. To close the gap: photographed or generated texture maps for baked cheese, crust, sauce, pepperoni and mushroom slices; sculpted 3D models for the crust rim, mushroom slice and sausage crumble.
- iPhone 13 performance with ambient occlusion and 512 px pizza textures is unmeasured.
