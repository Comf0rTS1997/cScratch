/**
	{
		"api":1,
		"name":"Format JSON",
		"description":"Cleans and formats JSON documents, including JSON embedded in other text.",
		"author":"Ivan",
		"icon":"broom",
		"tags":"json,prettify,clean,indent"
	}
**/

const JSON_INDENT = 2;
const INVALID_JSON_MESSAGE = "Invalid JSON";
const LINE_FEED = "\n";
const CARRIAGE_RETURN = "\r";
const QUOTE = '"';
const BACKSLASH = "\\";
const OBJECT_OPEN = "{";
const OBJECT_CLOSE = "}";
const ARRAY_OPEN = "[";
const ARRAY_CLOSE = "]";
const JSON_WHITESPACE = " \t\r\n";
const OBJECT_FIRST_CHARS = '"}';
const ARRAY_FIRST_CHARS = '"-0123456789[{]tfn';
const HAS_TEXT = /\S/;

// Bounds how many nested ranges one failed parse can force the search to retry.
const MAX_NESTING_DEPTH = 100;

function main(state) {
	const whole = formatJson(state.text);
	if (whole !== null) {
		state.text = whole;
		return;
	}

	const embedded = formatEmbeddedJson(state.text);
	if (embedded === null) {
		state.postError(INVALID_JSON_MESSAGE);
		return;
	}

	state.text = embedded;
}

function formatJson(text) {
	try {
		return JSON.stringify(JSON.parse(text), null, JSON_INDENT);
	}
	catch (error) {
		// Both a syntax error and a value too deep to stringify mean the text is not usable JSON.
		return null;
	}
}

function formatEmbeddedJson(text) {
	const found = [];
	collectJson(text, findBalancedRanges(text), found);
	return found.length === 0 ? null : layOut(text, found);
}

// One string-aware pass that returns the closed bracket ranges as a forest, outermost first.
function findBalancedRanges(text) {
	const roots = [];
	const stack = [];
	let inString = false;

	for (let index = 0; index < text.length; index++) {
		const char = text[index];
		if (inString) {
			if (char === BACKSLASH && !isLineBreak(text[index + 1])) {
				index++;
			}
			else if (char === QUOTE || isLineBreak(char)) {
				// JSON strings cannot span lines, so a line break ends a string opened by a stray quote.
				inString = false;
			}
			continue;
		}

		if (char === QUOTE) {
			// Quotes outside any bracket are prose and must not hide the JSON that follows.
			inString = stack.length > 0;
		}
		else if (char === OBJECT_OPEN || char === ARRAY_OPEN) {
			openRange(stack, char, index);
		}
		else if (char === OBJECT_CLOSE || char === ARRAY_CLOSE) {
			closeRange(stack, roots, char, index);
		}
	}

	return adoptUnclosedChildren(roots, stack);
}

function isLineBreak(char) {
	return char === LINE_FEED || char === CARRIAGE_RETURN;
}

function openRange(stack, opener, start) {
	stack.push({
		closer: opener === OBJECT_OPEN ? OBJECT_CLOSE : ARRAY_CLOSE,
		start: start,
		// Frames past the depth cap still pair up brackets but never become ranges.
		children: stack.length < MAX_NESTING_DEPTH ? [] : null
	});
}

function closeRange(stack, roots, closer, end) {
	const frame = stack[stack.length - 1];
	if (frame === undefined || frame.closer !== closer) {
		return;
	}

	stack.pop();
	if (frame.children === null) {
		return;
	}

	const parent = stack[stack.length - 1];
	const siblings = parent === undefined ? roots : parent.children;
	siblings.push({ start: frame.start, end: end, children: frame.children });
}

// Ranges inside an opener that never closed are still valid candidates, in document order.
function adoptUnclosedChildren(roots, stack) {
	for (const frame of stack) {
		if (frame.children === null) {
			continue;
		}

		for (const child of frame.children) {
			roots.push(child);
		}
	}

	return roots;
}

// Tries each outermost range and only looks inside the ones that are not JSON.
function collectJson(text, nodes, found) {
	for (const node of nodes) {
		const formatted = formatRange(text, node);
		if (formatted === null) {
			collectJson(text, node.children, found);
			continue;
		}

		found.push({ start: node.start, end: node.end + 1, formatted: formatted });
	}
}

function formatRange(text, node) {
	if (!startsLikeJson(text, node.start)) {
		return null;
	}

	return formatJson(text.slice(node.start, node.end + 1));
}

// Cheap screen that spares prose like [INFO] and {name} a failed parse and its exception.
function startsLikeJson(text, start) {
	let next = start + 1;
	while (next < text.length && JSON_WHITESPACE.includes(text[next])) {
		next++;
	}

	if (next >= text.length) {
		return false;
	}

	const allowed = text[start] === OBJECT_OPEN ? OBJECT_FIRST_CHARS : ARRAY_FIRST_CHARS;
	return allowed.includes(text[next]);
}

function layOut(text, found) {
	const parts = [];
	let position = 0;
	let lineHasText = false;

	for (let index = 0; index < found.length; index++) {
		const item = found[index];
		let gap = text.slice(position, item.start);
		if (index > 0) {
			gap = breakBeforeTrailingText(gap);
		}

		lineHasText = endsLineWithText(gap, lineHasText);
		parts.push(lineHasText ? trimInlineEnd(gap) + LINE_FEED : gap, item.formatted);
		lineHasText = true;
		position = item.end;
	}

	parts.push(breakBeforeTrailingText(text.slice(position)));
	return parts.join("");
}

// Text that follows a formatted value on its line moves to a line of its own.
function breakBeforeTrailingText(gap) {
	const lineEnd = gap.search(/[\r\n]/);
	const sameLine = lineEnd === -1 ? gap : gap.slice(0, lineEnd);
	if (!HAS_TEXT.test(sameLine)) {
		return gap;
	}

	return LINE_FEED + trimInlineStart(gap);
}

function endsLineWithText(segment, previous) {
	const lineStart = Math.max(segment.lastIndexOf(LINE_FEED), segment.lastIndexOf(CARRIAGE_RETURN)) + 1;
	return (lineStart === 0 && previous) || HAS_TEXT.test(segment.slice(lineStart));
}

function isInlineSpace(char) {
	return char === " " || char === "\t";
}

function trimInlineStart(segment) {
	let start = 0;
	while (start < segment.length && isInlineSpace(segment[start])) {
		start++;
	}

	return segment.slice(start);
}

// A loop, because a regex like /[ \t]+$/ rescans long space runs once per start position.
function trimInlineEnd(segment) {
	let end = segment.length;
	while (end > 0 && isInlineSpace(segment[end - 1])) {
		end--;
	}

	return segment.slice(0, end);
}
