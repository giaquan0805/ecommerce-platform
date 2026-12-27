const colorMap: Record<string, string> = {
	đen: "#252525",
	trắng: "#ffffff",
	đỏ: "#d32f2f",
	xanh: "#2563eb",
	"xanh dương": "#2563eb",
	"xanh lá": "#388e3c",
	"xanh rêu": "#66754c",
	"xanh navy": "#203552",
	navy: "#203552",
	"xanh jean": "#567a9f",
	"xanh denim": "#567a9f",
	vàng: "#fbc02d",
	cam: "#f57c00",
	hồng: "#ec91ad",
	tím: "#8e44ad",
	nâu: "#795548",
	xám: "#9e9e9e",
	ghi: "#9e9e9e",
	be: "#d8c3a5",
	kem: "#fff1d6",
	"đen wash": "#454545",

	black: "#252525",
	white: "#ffffff",
	red: "#d32f2f",
	blue: "#2563eb",
	green: "#388e3c",
	beige: "#d8c3a5",
	gray: "#9e9e9e",
	grey: "#9e9e9e",
	brown: "#795548",
	pink: "#ec91ad",
};

export const getColorHex = (color: string): string | undefined => {
	const normalized = color.trim().toLowerCase().normalize("NFC");

	if (/^#(?:[0-9a-f]{3}|[0-9a-f]{6})$/i.test(normalized)) {
		return normalized;
	}

	return colorMap[normalized];
};
