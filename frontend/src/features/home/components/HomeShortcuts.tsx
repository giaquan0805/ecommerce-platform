const shortcuts = [
	{
		label: "Ưu đãi đặc biệt",
		image: "shopee-premium.png",
	},
	{
		label: "Giá tốt mỗi ngày",
		image: "deal-1k.png",
	},
	{
		label: "Ưu đãi hoàn xu",
		image: "cashback.png",
	},
	{
		label: "Ưu đãi vận chuyển",
		image: "freeship-xtra.png",
	},
	{
		label: "Thời trang hàng hiệu",
		image: "special-offer.png",
	},
	{
		label: "Thời trang xuống phố",
		image: "new-sale.png",
	},
];

export const HomeShortcuts = () => {
	return (
		<section className="home-shortcuts">
			{shortcuts.map((item) => (
				<div key={item.label} className="home-shortcut">
					<img
						src={`/images/suggestion-category/${item.image}`}
						alt=""
						className="home-shortcut__image"
					/>

					<span>{item.label}</span>
				</div>
			))}
		</section>
	);
};
