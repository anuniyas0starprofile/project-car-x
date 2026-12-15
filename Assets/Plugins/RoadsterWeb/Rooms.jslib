mergeInto(LibraryManager.library, {
  RoadsterTiltSteering: function () {
    return window.roadsterRooms ? window.roadsterRooms.steering() : 0;
  },
  RoadsterRoomsSync: function (active, x, y, z, qx, qy, qz, qw) {
    if (window.roadsterRooms) window.roadsterRooms.sync(active ? [x, y, z, qx, qy, qz, qw] : null);
  },
  RoadsterRoomsReceive: function () {
    var data = window.roadsterRooms && window.roadsterRooms.take();
    if (!data) return 0;
    var size = lengthBytesUTF8(data) + 1;
    var buffer = _malloc(size);
    stringToUTF8(data, buffer, size);
    return buffer;
  },
  RoadsterRoomsFree: function (buffer) { _free(buffer); },
  RoadsterRoomsColor: function () {
    return window.roadsterRooms ? window.roadsterRooms.color() : 0;
  },
  RoadsterRoomsSelectColor: function (color) {
    if (window.roadsterRooms) window.roadsterRooms.selectColor(color);
  },
  RoadsterOpenLobby: function () {
    if (window.roadsterRooms) window.roadsterRooms.open();
  },
  RoadsterJoinMultiplayer: function () {
    if (window.roadsterRooms) window.roadsterRooms.enter();
  },
  RoadsterLeaveLobby: function () {
    if (window.roadsterRooms) window.roadsterRooms.leave();
  }
});
