$(document).on('click', '[data-get]', e => {
    const url = e.currentTarget.dataset.get;
    location = url || location;
});

$(document).on('change', '#FilterInfo_After', e => {
    var afterDate = e.target.value;
    $('#FilterInfo_Before').attr('max', afterDate || '')
});

$(document).on('change', '#FilterInfo_Before', e => {
    var beforeDate = e.target.value;
    $('#FilterInfo_After').attr('min', beforeDate || '')
});