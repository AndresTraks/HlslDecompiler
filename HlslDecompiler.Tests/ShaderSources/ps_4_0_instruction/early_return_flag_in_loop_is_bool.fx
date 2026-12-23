cbuffer C : register(b0)
{
	float4 pal[16];
	int n;
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	int4 r1;
	int3 r2;
	r0 = float4(0, 0, 0, 0);
	r1.xy = int2(0, 0);
	while (true) {
		r1.z = (r1.x >= n) ? -1 : 0;
		r1.y = 0;
		if (r1.z != 0) break;
		r1.z = (pal[r1.x].w >= texcoord.x) ? -1 : 0;
		if (r1.z != 0) {
			r0 = pal[r1.x];
			r1.y = -1;
			break;
		}
		r1.x = r1.x + 1;
		r1.xy = r1.xz;
		r0 = float4(0, 0, 0, 0);
	}
	r0 = (r1.y != 0) ? r0 : float4(1, 0, 1, 1);
	r1 = int4(0, 0, 0, 0);
	r2.xy = int2(0, 0);
	while (true) {
		r2.z = (r2.x >= n) ? -1 : 0;
		r2.y = 0;
		if (r2.z != 0) break;
		r2.z = (pal[r2.x].w >= texcoord.y) ? -1 : 0;
		if (r2.z != 0) {
			r1 = asint(pal[r2.x]);
			r2.y = -1;
			break;
		}
		r2.x = r2.x + 1;
		r2.xy = r2.xz;
		r1 = int4(0, 0, 0, 0);
	}
	r1 = (r2.y != 0) ? r1 : int4(1065353216, 0, 1065353216, 1065353216);
	o = r0 * asfloat(r1);

	return o;
}
