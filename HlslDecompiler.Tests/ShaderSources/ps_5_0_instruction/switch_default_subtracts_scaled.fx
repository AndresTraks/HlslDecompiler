cbuffer C : register(b0)
{
	int mode;
	int count;
	float4 colors[8];
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	int2 r1;
	r0 = float4(0, 0, 0, 0);
	r1.x = 0;
	while (true) {
		r1.y = (r1.x >= count) ? -1 : 0;
		if (r1.y != 0) break;
		r1.y = r1.x + mode;
		r1.y = r1.y & 3;
		switch (r1.y) {
			case 0:
			r0 = r0 + colors[r1.x];
			break;
			case 1:
			r0 = r0 * colors[r1.x];
			break;
			case 2:
			r0 = max(r0, colors[r1.x]);
			break;
			default:
			r0 = -(colors[r1.x]) * texcoord.x + r0;
			break;
		}
		r1.x = r1.x + 1;
	}
	o = r0;

	return o;
}
