const tagInput = document.querySelector("#tag-string");
const tagCounter = document.querySelector("#tag-counter");

function updateTagCount()
{
    const tags = [...new Set(tagInput.value.trim().split(/\s+/).filter(Boolean))];
    tagCounter.textContent = `${tags.length} tags`;
}

tagInput.addEventListener("input", updateTagCount);
updateTagCount();