/**
     {
         "api":1,
         "name":"Natural Sort Lines",
         "description":"Sort lines with smart handling of numbers.",
         "author":"Sebastiaan Besselsen",
         "icon":"sort-numbers",
         "tags":"sort,natural,natsort"
     }
 **/

const collator = new Intl.Collator(undefined, {numeric: true, sensitivity: 'base'});

function main(input) {
    let sorted = input.text.replace(/\n$/, '').split('\n')
        .sort(collator.compare)
        .join('\n');

    if (sorted === input.text) {
        sorted = sorted.split('\n').reverse().join('\n');
    }
    input.text = sorted;
}
