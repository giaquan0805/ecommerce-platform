export const getProductStatus = (status?: string) => {
	switch (status) {
		case "Draft":
			return { label: "Bản nháp", color: "secondary" };

		case "Active":
			return { label: "Đang bán", color: "success" };

		case "Hidden":
			return { label: "Ngừng bán", color: "warning" };

		case "Archived":
			return { label: "Đã lưu trữ", color: "dark" };

		default:
			return {
				label: status ?? "Không xác định",
				color: "secondary",
			};
	}
};
