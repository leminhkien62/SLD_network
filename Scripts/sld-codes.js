/*! SLD Network - Offline Scannable QR Code (ISO/IEC 18004) & Code 128B Canvas Renderer */
(function (global) {
    'use strict';

    // --- GF(256) Math for QR Reed-Solomon (primitive poly 0x11d) ---
    var EXP = new Array(512);
    var LOG = new Array(256);
    (function initGF() {
        var x = 1;
        for (var i = 0; i < 255; i++) {
            EXP[i] = x;
            EXP[i + 255] = x;
            LOG[x] = i;
            x <<= 1;
            if (x & 0x100) x ^= 0x11d;
        }
        LOG[0] = 0;
    })();

    function gfMul(a, b) {
        if (a === 0 || b === 0) return 0;
        return EXP[LOG[a] + LOG[b]];
    }

    function rsGeneratorPoly(ecCount) {
        var g = [1];
        for (var i = 0; i < ecCount; i++) {
            var next = new Array(g.length + 1).fill(0);
            var factor = EXP[i];
            for (var j = 0; j < g.length; j++) {
                next[j] ^= g[j];
                next[j + 1] ^= gfMul(g[j], factor);
            }
            g = next;
        }
        return g;
    }

    function rsComputeEC(data, ecCount) {
        var gen = rsGeneratorPoly(ecCount);
        var buf = data.slice();
        for (var i = 0; i < ecCount; i++) buf.push(0);
        for (var i = 0; i < data.length; i++) {
            var coef = buf[i];
            if (coef !== 0) {
                for (var j = 0; j < gen.length; j++) {
                    buf[i + j] ^= gfMul(gen[j], coef);
                }
            }
        }
        return buf.slice(data.length);
    }

    // Version specs for Error Correction Level M (Versions 1..10)
    // [totalDataBytes, ecBytesPerBlock, numBlocksGroup1, dataBytesGroup1, numBlocksGroup2, dataBytesGroup2, alignCoords]
    var QR_M = {
        1:  [16,  10, 1, 16, 0, 0, []],
        2:  [28,  16, 1, 28, 0, 0, [6, 18]],
        3:  [44,  26, 1, 44, 0, 0, [6, 22]],
        4:  [64,  18, 2, 32, 0, 0, [6, 26]],
        5:  [86,  24, 2, 43, 0, 0, [6, 30]],
        6:  [108, 16, 4, 27, 0, 0, [6, 34]],
        7:  [124, 18, 4, 31, 0, 0, [6, 22, 38]],
        8:  [154, 22, 2, 38, 2, 39, [6, 24, 42]],
        9:  [182, 22, 3, 36, 2, 37, [6, 26, 46]],
        10: [216, 26, 4, 43, 1, 44, [6, 28, 50]]
    };

    function utf8Bytes(str) {
        var bytes = [];
        for (var i = 0; i < str.length; i++) {
            var c = str.charCodeAt(i);
            if (c < 0x80) bytes.push(c);
            else if (c < 0x800) {
                bytes.push(0xc0 | (c >> 6), 0x80 | (c & 0x3f));
            } else if (c >= 0xd800 && c <= 0xdbff && i + 1 < str.length) {
                var c2 = str.charCodeAt(++i);
                var cp = 0x10000 + (((c & 0x3ff) << 10) | (c2 & 0x3ff));
                bytes.push(0xf0 | (cp >> 18), 0x80 | ((cp >> 12) & 0x3f), 0x80 | ((cp >> 6) & 0x3f), 0x80 | (cp & 0x3f));
            } else {
                bytes.push(0xe0 | (c >> 12), 0x80 | ((c >> 6) & 0x3f), 0x80 | (c & 0x3f));
            }
        }
        return bytes;
    }

    function encodeQRMatrix(text) {
        var bytes = utf8Bytes(text || ' ');
        var ver = 1;
        while (ver <= 10) {
            var headerBits = (ver <= 9) ? 12 : 20; // 4 mode + 8/16 len
            var capBytes = QR_M[ver][0];
            if (Math.ceil((headerBits + bytes.length * 8) / 8) <= capBytes) break;
            ver++;
        }
        if (ver > 10) {
            ver = 10;
            bytes = bytes.slice(0, 213);
        }

        var spec = QR_M[ver];
        var totalData = spec[0];
        var ecPerBlk = spec[1];
        var g1Count = spec[2], g1Data = spec[3];
        var g2Count = spec[4], g2Data = spec[5];
        var aligns = spec[6];

        // Build bitstream
        var bits = [];
        function pushBits(val, len) {
            for (var i = len - 1; i >= 0; i--) bits.push((val >> i) & 1);
        }
        pushBits(4, 4); // Byte mode
        pushBits(bytes.length, ver <= 9 ? 8 : 16);
        for (var i = 0; i < bytes.length; i++) pushBits(bytes[i], 8);
        var maxBits = totalData * 8;
        pushBits(0, Math.min(4, maxBits - bits.length));
        while (bits.length % 8 !== 0) bits.push(0);
        var pad = [0xec, 0x11], pi = 0;
        while (bits.length < maxBits) {
            pushBits(pad[pi % 2], 8);
            pi++;
        }

        var dataBytes = [];
        for (var i = 0; i < bits.length; i += 8) {
            var b = 0;
            for (var j = 0; j < 8; j++) b = (b << 1) | bits[i + j];
            dataBytes.push(b);
        }

        // Split into blocks & compute EC
        var dataBlocks = [], ecBlocks = [], offset = 0;
        for (var b = 0; b < g1Count; b++) {
            var blk = dataBytes.slice(offset, offset + g1Data);
            offset += g1Data;
            dataBlocks.push(blk);
            ecBlocks.push(rsComputeEC(blk, ecPerBlk));
        }
        for (var b = 0; b < g2Count; b++) {
            var blk = dataBytes.slice(offset, offset + g2Data);
            offset += g2Data;
            dataBlocks.push(blk);
            ecBlocks.push(rsComputeEC(blk, ecPerBlk));
        }

        // Interleave
        var finalBytes = [];
        var maxD = Math.max(g1Data, g2Data);
        for (var i = 0; i < maxD; i++) {
            for (var b = 0; b < dataBlocks.length; b++) {
                if (i < dataBlocks[b].length) finalBytes.push(dataBlocks[b][i]);
            }
        }
        for (var i = 0; i < ecPerBlk; i++) {
            for (var b = 0; b < ecBlocks.length; b++) {
                finalBytes.push(ecBlocks[b][i]);
            }
        }

        var size = ver * 4 + 17;
        var mat = [], isFunc = [];
        for (var r = 0; r < size; r++) {
            mat.push(new Array(size).fill(0));
            isFunc.push(new Array(size).fill(false));
        }

        function setFunc(r, c, v) {
            if (r >= 0 && r < size && c >= 0 && c < size) {
                mat[r][c] = v ? 1 : 0;
                isFunc[r][c] = true;
            }
        }

        function drawFinder(top, left) {
            for (var r = -1; r <= 7; r++) {
                for (var c = -1; c <= 7; c++) {
                    var rr = top + r, cc = left + c;
                    if (rr < 0 || rr >= size || cc < 0 || cc >= size) continue;
                    var on = (r >= 0 && r <= 6 && c >= 0 && c <= 6) &&
                             (r === 0 || r === 6 || c === 0 || c === 6 || (r >= 2 && r <= 4 && c >= 2 && c <= 4));
                    setFunc(rr, cc, on);
                }
            }
        }
        drawFinder(0, 0);
        drawFinder(0, size - 7);
        drawFinder(size - 7, 0);

        // Timing patterns
        for (var i = 8; i < size - 8; i++) {
            setFunc(6, i, i % 2 === 0);
            setFunc(i, 6, i % 2 === 0);
        }

        // Dark module
        setFunc(size - 8, 8, true);

        // Alignment patterns
        for (var i = 0; i < aligns.length; i++) {
            for (var j = 0; j < aligns.length; j++) {
                var ar = aligns[i], ac = aligns[j];
                if (isFunc[ar][ac]) continue;
                for (var dr = -2; dr <= 2; dr++) {
                    for (var dc = -2; dc <= 2; dc++) {
                        setFunc(ar + dr, ac + dc, Math.max(Math.abs(dr), Math.abs(dc)) !== 1);
                    }
                }
            }
        }

        // Reserve format info
        for (var i = 0; i < 9; i++) {
            if (i !== 6) { isFunc[8][i] = true; isFunc[i][8] = true; }
        }
        for (var i = size - 8; i < size; i++) {
            isFunc[8][i] = true; isFunc[i][8] = true;
        }
        if (ver >= 7) {
            for (var i = 0; i < 6; i++) {
                for (var j = 0; j < 3; j++) {
                    isFunc[i][size - 11 + j] = true;
                    isFunc[size - 11 + j][i] = true;
                }
            }
            // Version info bits (EC M doesn't change version info)
            var vInfo = ver << 12;
            var rem = vInfo;
            for (var b = 17; b >= 12; b--) if ((rem >> b) & 1) rem ^= (0x1f25 << (b - 12));
            var vBits = vInfo | rem;
            for (var i = 0; i < 18; i++) {
                var bit = (vBits >> i) & 1;
                var r = Math.floor(i / 3), c = size - 11 + (i % 3);
                mat[r][c] = bit; mat[c][r] = bit;
            }
        }

        // Place data bits
        var allBits = [];
        for (var i = 0; i < finalBytes.length; i++) {
            for (var b = 7; b >= 0; b--) allBits.push((finalBytes[i] >> b) & 1);
        }
        var bitIdx = 0, dir = -1, col = size - 1;
        while (col > 0) {
            if (col === 6) col--;
            for (var rowIdx = 0; rowIdx < size; rowIdx++) {
                var r = dir === -1 ? (size - 1 - rowIdx) : rowIdx;
                for (var dc = 0; dc < 2; dc++) {
                    var c = col - dc;
                    if (!isFunc[r][c]) {
                        mat[r][c] = bitIdx < allBits.length ? allBits[bitIdx++] : 0;
                    }
                }
            }
            dir = -dir;
            col -= 2;
        }

        // Mask 0 (even checkerboard (r+c)%2==0) + Format info for EC M (00), Mask 0 (000)
        // EC M = 00 -> 15-bit format for (00, 000) XOR 0x5412 = 0x5412? Let's compute BCH(15,5):
        // Data = (0 << 3) | 0 = 0, Wait: EC M is 00 in standard!
        // Standard EC indicators: L=01, M=00, Q=11, H=10.
        // For M (00) + mask 0 (000): data=0 -> BCH=0 -> XOR 0x5412 = 0x5412!
        // Let's test all 8 masks and pick best penalty or use mask 0 with exact BCH:
        function getFormatBits(mask) {
            var data = (0 << 3) | mask; // M = 00
            var rem = data << 10;
            for (var b = 14; b >= 10; b--) if ((rem >> b) & 1) rem ^= (0x537 << (b - 10));
            return ((data << 10) | rem) ^ 0x5412;
        }

        var bestMask = 0, bestScore = 1e9;
        for (var m = 0; m < 8; m++) {
            var score = 0;
            for (var r = 0; r < size; r++) {
                var run = 1, prev = -1;
                for (var c = 0; c < size; c++) {
                    var v = mat[r][c];
                    if (!isFunc[r][c]) {
                        var inv = (m === 0 && (r + c) % 2 === 0) ||
                                  (m === 1 && r % 2 === 0) ||
                                  (m === 2 && c % 3 === 0) ||
                                  (m === 3 && (r + c) % 3 === 0) ||
                                  (m === 4 && (Math.floor(r / 2) + Math.floor(c / 3)) % 2 === 0) ||
                                  (m === 5 && ((r * c) % 2 + (r * c) % 3) === 0) ||
                                  (m === 6 && (((r * c) % 2 + (r * c) % 3) % 2) === 0) ||
                                  (m === 7 && (((r + c) % 2 + (r * c) % 3) % 2) === 0);
                        if (inv) v ^= 1;
                    }
                    if (v === prev) { run++; if (run === 5) score += 3; else if (run > 5) score++; }
                    else { prev = v; run = 1; }
                }
            }
            if (score < bestScore) { bestScore = score; bestMask = m; }
        }

        for (var r = 0; r < size; r++) {
            for (var c = 0; c < size; c++) {
                if (!isFunc[r][c]) {
                    var inv = (bestMask === 0 && (r + c) % 2 === 0) ||
                              (bestMask === 1 && r % 2 === 0) ||
                              (bestMask === 2 && c % 3 === 0) ||
                              (bestMask === 3 && (r + c) % 3 === 0) ||
                              (bestMask === 4 && (Math.floor(r / 2) + Math.floor(c / 3)) % 2 === 0) ||
                              (bestMask === 5 && ((r * c) % 2 + (r * c) % 3) === 0) ||
                              (bestMask === 6 && (((r * c) % 2 + (r * c) % 3) % 2) === 0) ||
                              (bestMask === 7 && (((r + c) % 2 + (r * c) % 3) % 2) === 0);
                    if (inv) mat[r][c] ^= 1;
                }
            }
        }

        var fmt = getFormatBits(bestMask);
        for (var i = 0; i < 15; i++) {
            var bit = (fmt >> i) & 1;
            // Copy 1 (top-left): bit 0 at (0,8) .. bit 14 at (8,0)
            if (i < 6) mat[i][8] = bit;
            else if (i === 6) mat[7][8] = bit;
            else if (i === 7) mat[8][8] = bit;
            else if (i === 8) mat[8][7] = bit;
            else mat[8][14 - i] = bit;

            // Copy 2: bit 0..7 at (8, size-1..size-8), bit 8..14 at (size-7..size-1, 8)
            if (i < 8) mat[8][size - 1 - i] = bit;
            else mat[size - 15 + i][8] = bit;
        }
        return mat;
    }

    function drawQR(ctx, text, x, y, size) {
        var mat = encodeQRMatrix(text);
        var n = mat.length;
        var quiet = 2;
        var total = n + quiet * 2;
        var cell = size / total;
        ctx.save();
        ctx.fillStyle = '#ffffff';
        ctx.fillRect(x, y, size, size);
        ctx.fillStyle = '#000000';
        for (var r = 0; r < n; r++) {
            for (var c = 0; c < n; c++) {
                if (mat[r][c]) {
                    ctx.fillRect(x + (c + quiet) * cell, y + (r + quiet) * cell, Math.ceil(cell), Math.ceil(cell));
                }
            }
        }
        ctx.restore();
    }

    // --- Code 128B Encoder ---
    var C128_PATTERNS = [
        "212222","222122","222221","121223","121322","131222","122213","122312","132212","221213",
        "221312","231212","112232","122132","122231","113222","123122","123221","223211","221132",
        "221231","213212","223112","312131","311222","321122","321221","312212","322112","322211",
        "212123","212321","232121","111323","131123","131321","112313","132113","132311","211313",
        "231113","231311","112133","112331","132131","113123","113321","133121","313121","211331",
        "231131","213113","213311","213131","311123","311321","331121","312113","312311","332111",
        "314111","221411","431111","111224","111422","121124","121421","141122","141221","112214",
        "112412","122114","122411","142112","142211","241211","221114","413111","241112","134111",
        "111242","121142","121241","114212","124112","124211","411212","421112","421211","212141",
        "214121","412121","111143","111341","131141","114113","114311","411113","411311","113141",
        "114131","311141","411131","211412","211214","211232","2331112"
    ];

    function drawCode128(ctx, text, x, y, w, h, showText) {
        var str = (text || 'SLD').replace(/[^\x20-\x7e]/g, '?');
        var codes = [104]; // Start B
        var checksum = 104;
        for (var i = 0; i < str.length; i++) {
            var v = str.charCodeAt(i) - 32;
            codes.push(v);
            checksum += v * (i + 1);
        }
        codes.push(checksum % 103);
        codes.push(106); // Stop

        var totalModules = 20; // 10 quiet left + 10 quiet right
        for (var i = 0; i < codes.length; i++) {
            var p = C128_PATTERNS[codes[i]];
            for (var j = 0; j < p.length; j++) totalModules += parseInt(p[j], 10);
        }

        var modW = w / totalModules;
        var barH = showText ? Math.max(10, h - 14) : h;

        ctx.save();
        ctx.fillStyle = '#ffffff';
        ctx.fillRect(x, y, w, h);
        ctx.fillStyle = '#000000';

        var curX = x + 10 * modW;
        for (var i = 0; i < codes.length; i++) {
            var p = C128_PATTERNS[codes[i]];
            for (var j = 0; j < p.length; j++) {
                var len = parseInt(p[j], 10) * modW;
                if (j % 2 === 0) {
                    ctx.fillRect(curX, y, Math.max(1, len), barH);
                }
                curX += len;
            }
        }

        if (showText) {
            ctx.font = '11px monospace';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'top';
            ctx.fillText(str, x + w / 2, y + barH + 2);
        }
        ctx.restore();
    }

    global.SldCodes = {
        drawQR: drawQR,
        drawCode128: drawCode128
    };
})(window);
