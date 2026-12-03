struct PS_IN
{
	float4 color : COLOR;
	nointerpolation int mode : MODE;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	switch (i.mode) {
		case 0:
		r0 = i.color + i.color;
		break;
		case 1:
		r0 = i.color.wzyx;
		break;
		default:
		r0 = -(i.color) + float4(1, 1, 1, 1);
		break;
	}
	o = r0;

	return o;
}
