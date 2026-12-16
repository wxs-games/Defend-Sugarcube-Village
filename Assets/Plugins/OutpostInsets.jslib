mergeInto(LibraryManager.library, {
    Outpost_GetInsets: function (p) {
        try {
            var api = typeof tt !== 'undefined' ? tt :
                (typeof GameGlobal !== 'undefined' ? GameGlobal.tt : null);
            if (!api || !api.getSystemInfoSync) return 0;
            var info = api.getSystemInfoSync();
            var h = info.windowHeight || info.screenHeight;
            var w = info.windowWidth || info.screenWidth;
            if (!(w > 0 && h > 0)) return 0;
            var safe = info.safeArea || {};
            var top = Math.max(info.statusBarHeight || 0, safe.top || 0);
            var menu = api.getMenuButtonBoundingClientRect && api.getMenuButtonBoundingClientRect();
            var valid = menu && menu.bottom > top && menu.bottom < h * .3 && menu.left > 0;
            // Normalized window coordinates. Unity's backing canvas can be scaled independently.
            HEAPF32[p >> 2] = top / h;
            HEAPF32[(p >> 2) + 1] = Math.max(0, h - (safe.bottom || h)) / h;
            HEAPF32[(p >> 2) + 2] = (valid ? menu.bottom : top + 46) / h;
            HEAPF32[(p >> 2) + 3] = valid ? menu.left / w : .72;
            return valid ? 2 : 1;
        } catch (e) {
            return 0;
        }
    }
});
