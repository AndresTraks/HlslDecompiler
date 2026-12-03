struct PS_IN
{
	float4 color : COLOR;
	nointerpolation int2 mode : MODE;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float r2;
	float4 r1;
	switch (i.mode.x) {
		case 0:
		if (i.mode.y != 0) {
			r0 = i.color.x;
			r2 = asfloat(-1);
		} else {
			r1 = i.color + i.color;
			r2 = 0;
		}
		break;
		default:
		r1 = -(i.color) + float4(1, 1, 1, 1);
		r2 = 0;
		break;
	}
	o = r0;
	if (asint(r2.x) != 0) return o;
	o = r1;

	return o;
}
