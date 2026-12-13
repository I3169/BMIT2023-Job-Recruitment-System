(() => {
    let timer = null;

    $('#name').on('input', e => {
        clearTimeout(timer);
        timer = setTimeout(() => $('#f').submit(), 500);
    });

    $('#f select').on('change', e => $('#f').submit());

    // Auto refresh every 30 seconds (skipped while applicants are checked)
    setInterval(() => {
        const url = $('#state').data('url');
        if ($('[name=ids]:checked').length == 0 && typeof url === 'string') $('#target').load(url);
    }, 30000);

})();
