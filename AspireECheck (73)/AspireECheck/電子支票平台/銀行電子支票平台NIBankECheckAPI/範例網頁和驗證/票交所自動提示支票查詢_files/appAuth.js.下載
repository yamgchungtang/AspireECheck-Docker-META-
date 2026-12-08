window.appAuth = {
    setCookie: function (name, value, expiresUnix) {
        const d = new Date(expiresUnix * 1000);
        document.cookie = `${name}=${encodeURIComponent(value)}; expires=${d.toUTCString()}; path=/; secure; samesite=lax`;
    },
    getCookie: function (name) {
        const key = name + "=";
        const parts = document.cookie.split(';');
        for (let i = 0; i < parts.length; i++) {
            const c = parts[i].trim();
            if (c.indexOf(key) === 0) {
                return decodeURIComponent(c.substring(key.length));
            }
        }
        return "";
    },
    deleteCookie: function (name) {
        document.cookie = `${name}=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/`;
    }
};