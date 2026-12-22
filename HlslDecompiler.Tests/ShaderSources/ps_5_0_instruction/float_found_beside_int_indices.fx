cbuffer C : register(b0)
{
	int n;
	int m;
	float k;
};

Texture1D<float> t;

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	int r3;
	r0.yzw = int3(0, 0, 0);
	r1 = int4(0, -1, -1, 0);
	while (true) {
		r2.x = (r1.w >= n) ? -1 : 0;
		if (r2.x != 0) break;
		r2.xyz = r1.xyz;
		r2.w = 0;
		while (true) {
			r3 = (r2.w >= m) ? -1 : 0;
			if (r3.x != 0) break;
			r0.x = r1.w * m + r2.w;
			r0.x = asint(t.Load(r0.xy).x);
			r3 = (k < asfloat(r0.x)) ? -1 : 0;
			if (r3.x != 0) {
				r2.y = r1.w;
				r2.x = r0.x;
				r2.yz = r2.yw;
				break;
			}
			r2.w = r2.w + 1;
		}
		r0.x = (r2.y >= 0) ? -1 : 0;
		if (r0.x != 0) {
			r1.xyz = r2.xyz;
			break;
		}
		r1.w = r1.w + 1;
		r1.xyz = r2.xyz;
	}
	o.yz = (float2)r1.yz;
	o.w = 1;
	o.x = asfloat(r1.x);

	return o;
}
