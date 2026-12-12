$(document).on('click', '[data-get]', e => {
	const url = e.currentTarget.dataset.get;
	location = url || location;
});