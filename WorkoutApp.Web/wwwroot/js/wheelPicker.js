// ホイールピッカーの補助処理
// ※行を真ん中に止める動きは CSS の scroll-snap が担当し、ここでは「止まった位置が何行目か」を読むだけ

// 部品（要素）ごとの状態
const states = new WeakMap();

// スクロールが止まったとみなすまでの待ち時間（ミリ秒）
const SETTLE_DELAY = 120;

// 1行の高さを取得
function getItemHeight(element) {
    const item = element.querySelector('.wp-item');
    return item ? item.offsetHeight : 1;
}

// 行の数を取得
function getItemCount(element) {
    return element.querySelectorAll('.wp-item').length;
}

// 行番号を 0〜(行数-1) に収める
function clampIndex(element, index) {
    return Math.max(0, Math.min(index, getItemCount(element) - 1));
}

// 止まった位置の行番号を計算し、変わっていれば .NET 側へ知らせる
function reportSettledIndex(element, state) {
    const index = clampIndex(element, Math.round(element.scrollTop / getItemHeight(element)));
    if (index !== state.lastIndex) {
        state.lastIndex = index;
        state.dotNetRef.invokeMethodAsync('OnScrollSettled', index);
    }
}

// 初期化（スクロールの監視を開始し、選択中の行を真ん中に表示）
export function init(element, dotNetRef, index) {
    const state = { dotNetRef, lastIndex: index, timer: 0, onScroll: null };

    // スクロール中は何度も呼ばれるため、止まってから1回だけ行番号を読む
    state.onScroll = () => {
        clearTimeout(state.timer);
        state.timer = setTimeout(() => reportSettledIndex(element, state), SETTLE_DELAY);
    };
    element.addEventListener('scroll', state.onScroll, { passive: true });

    states.set(element, state);
    scrollToIndex(element, index, false);
}

// 指定した行を真ん中までスクロール（smooth が true ならなめらかに動かす）
export function scrollToIndex(element, index, smooth) {
    const target = clampIndex(element, index);
    const state = states.get(element);

    // 自分で動かしたスクロールは、.NET 側へ知らせ直さない
    if (state) {
        state.lastIndex = target;
    }

    element.scrollTo({ top: target * getItemHeight(element), behavior: smooth ? 'smooth' : 'instant' });
}

// 後片付け（スクロールの監視を終了）
export function dispose(element) {
    const state = states.get(element);
    if (!state) {
        return;
    }

    clearTimeout(state.timer);
    element.removeEventListener('scroll', state.onScroll);
    states.delete(element);
}
