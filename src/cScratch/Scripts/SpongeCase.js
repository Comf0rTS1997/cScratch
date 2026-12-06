/**
{
  "api": 1,
  "name": "Mocking Case (Sponge Case)",
  "description": "aLtErNaTeS tHe CaSe Of EvErY cHaRaCtEr",
  "author": "Paul Seelman",
  "icon": "pineapple",
  "tags": "mocking,mock,sponge,spongebob,bob,sarcasm,alternating,case,no,this,is,patrick"
}
**/
function spongeText(string) {
  const chars = [];
  let upper = false;

  // Iterating by code point keeps surrogate pairs such as emoji whole.
  for (const char of string) {
    chars.push(upper ? char.toUpperCase() : char.toLowerCase());
    upper = !upper;
  }

  return chars.join("");
}

function main(input) {
  input.text = spongeText(input.text);
}
