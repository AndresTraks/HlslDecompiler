struct PS_IN
{
	float4 color : COLOR;
	nointerpolation int2 mode : MODE;
};

float4 main(PS_IN i) : SV_Target
{
	int4 t0;
	float t1;
	float4 t2;
	switch (i.mode.x) {
		case 0:
			t0 = 0;
			t2 = 0;
			if (i.mode.y != 0) {
				t0 = asint(i.color.x);
				t1 = -1;
			} else {
				t1 = 0;
				t2 = 2 * i.color;
			}
			break;
		default:
			t1 = 0;
			t2 = 1 - i.color;
			break;
	}
	if (t1 != 0) return asfloat(t0);
	return t2;
}
