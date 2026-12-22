cbuffer C : register(b0)
{
	int n;
	float k;
};

Texture1D<float> t;

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int r2;
	r0.yzw = int3(0, 0, 0);
	r1.xy = int2(0, 0);
	r0.x = 0;
	while (true) {
		r1.z = (r0.x >= n) ? -1 : 0;
		if (r1.z != 0) break;
		r1.z = asint(t.Load(r0.xy).x);
		r1.w = (asfloat(r1.z) < k) ? -1 : 0;
		if (r1.w != 0) {
			r1.w = asint(asfloat(r1.y) + 1);
			r2 = r0.x + 1;
			r1.y = r1.w;
			r0.x = r2.x;
			continue;
		}
		r1.x = asint(asfloat(r1.z) + asfloat(r1.x));
		r1.z = (10 < asfloat(r1.x)) ? -1 : 0;
		if (r1.z != 0) {
			r1.x = 1092616192;
			break;
		}
		r0.x = r0.x + 1;
	}
	o.xy = asfloat(r1.xy);
	o.zw = float2(0, 1);

	return o;
}
