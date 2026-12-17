/*! SLD-Network Multi-Language Switcher: Tiếng Việt (vi) / English (en) / 中文 (zh) */
(function () {
    'use strict';

    var DICT = {
        // Navigation & Common
        "Dashboard": { vi: "Tổng quan", zh: "仪表盘" },
        "Templates": { vi: "Mẫu tem", zh: "标签模板" },
        "Designer": { vi: "Thiết kế tem", zh: "标签设计器" },
        "Print": { vi: "In tem", zh: "打印" },
        "Printers": { vi: "Máy in", zh: "打印机" },
        "Print Jobs": { vi: "Lệnh in", zh: "打印任务" },
        "Jobs": { vi: "Lệnh in", zh: "任务" },
        "Agents": { vi: "Print Agents", zh: "打印代理" },
        "Connectors": { vi: "Nguồn dữ liệu", zh: "数据连接器" },
        "Print Profiles": { vi: "Hồ sơ in", zh: "打印配置" },
        "Users": { vi: "Người dùng", zh: "用户管理" },
        "Users & Roles": { vi: "Người dùng & Phân quyền", zh: "用户与角色" },
        "Audit": { vi: "Nhật ký", zh: "审计日志" },
        "Audit Log": { vi: "Nhật ký hệ thống", zh: "系统审计" },
        "Notifications": { vi: "Thông báo", zh: "通知" },
        "Backups": { vi: "Sao lưu", zh: "备份" },
        "Branding": { vi: "Thương hiệu", zh: "品牌设置" },
        "Settings": { vi: "Cài đặt", zh: "系统设置" },
        "Sign out": { vi: "Đăng xuất", zh: "退出登录" },
        "Log out": { vi: "Đăng xuất", zh: "退出登录" },
        "Sign in": { vi: "Đăng nhập", zh: "登录" },
        "Login": { vi: "Đăng nhập", zh: "登录" },
        "Username": { vi: "Tên đăng nhập", zh: "用户名" },
        "Password": { vi: "Mật khẩu", zh: "密码" },
        "Save": { vi: "Lưu", zh: "保存" },
        "Cancel": { vi: "Hủy", zh: "取消" },
        "Delete": { vi: "Xóa", zh: "删除" },
        "Create": { vi: "Tạo mới", zh: "创建" },
        "Add": { vi: "Thêm", zh: "添加" },
        "Edit": { vi: "Sửa", zh: "编辑" },
        "Search": { vi: "Tìm kiếm", zh: "搜索" },
        "Refresh": { vi: "Làm mới", zh: "刷新" },
        "Close": { vi: "Đóng", zh: "关闭" },
        "Confirm": { vi: "Xác nhận", zh: "确认" },
        "Export": { vi: "Xuất", zh: "导出" },
        "Import": { vi: "Nhập", zh: "导入" },
        "Preview": { vi: "Xem trước", zh: "预览" },
        "Publish": { vi: "Xuất bản", zh: "发布" },
        "Published": { vi: "Đã xuất bản", zh: "已发布" },
        "Draft": { vi: "Bản nháp", zh: "草稿" },
        "Reprint": { vi: "In lại", zh: "重新打印" },
        "Status": { vi: "Trạng thái", zh: "状态" },
        "Actions": { vi: "Thao tác", zh: "操作" },
        "Name": { vi: "Tên", zh: "名称" },
        "Description": { vi: "Mô tả", zh: "描述" },
        "Folder": { vi: "Thư mục", zh: "文件夹" },
        "Folders": { vi: "Thư mục", zh: "文件夹" },
        "Tags": { vi: "Nhãn", zh: "标签" },
        "All": { vi: "Tất cả", zh: "全部" },
        "Favorites": { vi: "Yêu thích", zh: "收藏" },
        "Online": { vi: "Trực tuyến", zh: "在线" },
        "Offline": { vi: "Ngoại tuyến", zh: "离线" },
        "Active": { vi: "Hoạt động", zh: "启用" },
        "Disabled": { vi: "Đã khóa", zh: "已禁用" },
        "Enabled": { vi: "Bật", zh: "已启用" },
        "Role": { vi: "Vai trò", zh: "角色" },
        "Roles": { vi: "Vai trò", zh: "角色" },
        "Email": { vi: "Email", zh: "邮箱" },
        "Display name": { vi: "Tên hiển thị", zh: "显示名称" },
        "Legal name": { vi: "Tên đơn vị", zh: "机构名称" },
        "Support email": { vi: "Email hỗ trợ", zh: "支持邮箱" },

        // Designer UI
        "TEXT & DATA": { vi: "CHỮ & DỮ LIỆU", zh: "文本与数据" },
        "Text & Data": { vi: "Chữ & Dữ liệu", zh: "文本与数据" },
        "SHAPES": { vi: "HÌNH KHỐI", zh: "图形" },
        "Shapes": { vi: "Hình khối", zh: "图形" },
        "CONTEXT": { vi: "NGỮ CẢNH", zh: "上下文" },
        "Context": { vi: "Ngữ cảnh", zh: "上下文" },
        "LABEL": { vi: "NHÃN TEM", zh: "标签属性" },
        "Label": { vi: "Nhãn tem", zh: "标签" },
        "LAYERS": { vi: "LỚP (LAYERS)", zh: "图层" },
        "Layers": { vi: "Lớp (Layers)", zh: "图层" },
        "Text": { vi: "Chữ", zh: "文本" },
        "Rich text": { vi: "Văn bản định dạng", zh: "富文本" },
        "Barcode": { vi: "Mã vạch 1D", zh: "一维条码" },
        "QR code": { vi: "Mã QR 2D", zh: "二维码" },
        "Image": { vi: "Hình ảnh", zh: "图片" },
        "Table": { vi: "Bảng", zh: "表格" },
        "Rectangle": { vi: "Hình chữ nhật", zh: "矩形" },
        "Rounded": { vi: "Bo góc", zh: "圆角矩形" },
        "Ellipse": { vi: "Hình elip", zh: "椭圆" },
        "Triangle": { vi: "Tam giác", zh: "三角形" },
        "Diamond": { vi: "Hình thoi", zh: "菱形" },
        "Pentagon": { vi: "Ngũ giác", zh: "五边形" },
        "Hexagon": { vi: "Lục giác", zh: "六边形" },
        "Star": { vi: "Ngôi sao", zh: "星形" },
        "Arrow": { vi: "Mũi tên", zh: "箭头" },
        "Line": { vi: "Đường kẻ", zh: "直线" },
        "Label name": { vi: "Tên mẫu tem", zh: "标签名称" },
        "Size preset": { vi: "Khổ tem mẫu", zh: "尺寸预设" },
        "Orientation": { vi: "Hướng tem", zh: "方向" },
        "Landscape": { vi: "Ngang", zh: "横向" },
        "Portrait": { vi: "Dọc", zh: "纵向" },
        "Width (mm)": { vi: "Rộng (mm)", zh: "宽度 (mm)" },
        "Height (mm)": { vi: "Cao (mm)", zh: "高度 (mm)" },
        "Grid (mm)": { vi: "Lưới (mm)", zh: "网格 (mm)" },
        "Snap objects to grid": { vi: "Bắt dính lưới", zh: "对齐网格" },
        "Pan canvas": { vi: "Kéo khung nhìn", zh: "平移画布" },
        "Zoom": { vi: "Thu phóng", zh: "缩放" },
        "Maximize": { vi: "Phóng to", zh: "最大化" },
        "Help": { vi: "Trợ giúp", zh: "帮助" },
        "Save draft": { vi: "Lưu nháp", zh: "保存草稿" },
        "New template": { vi: "Tạo mẫu tem", zh: "新建模板" },
        "Create template": { vi: "Tạo mẫu tem", zh: "创建模板" },
        "New printer": { vi: "Thêm máy in", zh: "添加打印机" },
        "Add printer": { vi: "Thêm máy in", zh: "添加打印机" },
        "New user": { vi: "Tạo người dùng", zh: "新建用户" },
        "Copies": { vi: "Số bản", zh: "份数" },
        "Printer": { vi: "Máy in", zh: "打印机" },
        "Protocol": { vi: "Giao thức", zh: "协议" },
        "Address": { vi: "Địa chỉ", zh: "地址" }
    };

    var lang = localStorage.getItem('sld_lang') || 'vi';
    var origText = new WeakMap();
    var origPlaceholder = new WeakMap();
    var translating = false;

    function translateValue(raw, targetLang) {
        if (!raw) return raw;
        var trimmed = raw.trim();
        if (!trimmed) return raw;
        if (targetLang === 'en') return raw;
        var entry = DICT[trimmed];
        if (entry && entry[targetLang]) {
            return raw.replace(trimmed, entry[targetLang]);
        }
        return raw;
    }

    function applyToNode(node) {
        if (!node) return;
        if (node.nodeType === 3) { // Text node
            var parent = node.parentElement;
            if (!parent || parent.closest('#sld-lang-switcher') || parent.tagName === 'SCRIPT' || parent.tagName === 'STYLE' || parent.tagName === 'CODE' || parent.tagName === 'PRE') return;
            if (!origText.has(node)) {
                origText.set(node, node.nodeValue);
            }
            var base = origText.get(node);
            var next = (lang === 'en') ? base : translateValue(base, lang);
            if (node.nodeValue !== next) node.nodeValue = next;
        } else if (node.nodeType === 1) {
            if (node.id === 'sld-lang-switcher' || node.tagName === 'SCRIPT' || node.tagName === 'STYLE') return;
            if (node.hasAttribute && node.hasAttribute('placeholder')) {
                if (!origPlaceholder.has(node)) origPlaceholder.set(node, node.getAttribute('placeholder'));
                var bp = origPlaceholder.get(node);
                var np = (lang === 'en') ? bp : translateValue(bp, lang);
                if (node.getAttribute('placeholder') !== np) node.setAttribute('placeholder', np);
            }
            var children = node.childNodes;
            for (var i = 0; i < children.length; i++) applyToNode(children[i]);
        }
    }

    function translateAll() {
        if (translating) return;
        translating = true;
        try {
            document.documentElement.lang = (lang === 'zh') ? 'zh-CN' : lang;
            if (document.body) applyToNode(document.body);
            updateSwitcherUI();
        } finally {
            translating = false;
        }
    }

    function setLanguage(nextLang) {
        lang = nextLang;
        localStorage.setItem('sld_lang', lang);
        translateAll();
    }

    function updateSwitcherUI() {
        var btns = document.querySelectorAll('#sld-lang-switcher button');
        for (var i = 0; i < btns.length; i++) {
            var b = btns[i];
            var active = b.getAttribute('data-lang') === lang;
            b.style.background = active ? '#0f766e' : 'transparent';
            b.style.color = active ? '#ffffff' : '#334155';
        }
    }

    function mountSwitcher() {
        if (document.getElementById('sld-lang-switcher') || !document.body) return;
        var wrap = document.createElement('div');
        wrap.id = 'sld-lang-switcher';
        wrap.style.cssText = 'position:fixed;bottom:14px;right:14px;z-index:99999;display:flex;gap:2px;background:#ffffff;border:1px solid #cbd5e1;border-radius:999px;padding:3px;box-shadow:0 4px 12px rgba(15,23,42,0.12);font-family:sans-serif;';
        var langs = [
            { code: 'vi', label: 'VI' },
            { code: 'en', label: 'EN' },
            { code: 'zh', label: '中文' }
        ];
        langs.forEach(function (item) {
            var btn = document.createElement('button');
            btn.type = 'button';
            btn.setAttribute('data-lang', item.code);
            btn.textContent = item.label;
            btn.style.cssText = 'border:none;border-radius:999px;padding:4px 10px;font-size:11px;font-weight:700;cursor:pointer;transition:all 0.15s;';
            btn.onclick = function () { setLanguage(item.code); };
            wrap.appendChild(btn);
        });
        document.body.appendChild(wrap);
        updateSwitcherUI();
    }

    function boot() {
        mountSwitcher();
        translateAll();
        var observer = new MutationObserver(function (mutations) {
            if (translating) return;
            translating = true;
            try {
                for (var i = 0; i < mutations.length; i++) {
                    var m = mutations[i];
                    if (m.type === 'childList') {
                        for (var j = 0; j < m.addedNodes.length; j++) applyToNode(m.addedNodes[j]);
                    } else if (m.type === 'characterData') {
                        applyToNode(m.target);
                    }
                }
            } finally {
                translating = false;
            }
        });
        observer.observe(document.body, { childList: true, subtree: true, characterData: true });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }
})();
