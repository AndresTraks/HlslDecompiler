cbuffer C : register(b0)
{
	int n;
	float k;
};

Texture1D<float> t;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int r2;
	r0.yzw = int3(0, 0, 0);
	r1.x = n;
	r1.y = asint(sv_position.x);
	r0.x = 0;
	while (true) {
		r1.z = asint(t.Load(r0.xy).x);
		r1.z = asint(asfloat(r1.y) * 0.5 + asfloat(r1.z));
		r1.w = r0.x + 1;
		r2 = (asfloat(r1.z) < k) ? -1 : 0;
		if (r2.x != 0) {
			r1.y = r1.z;
			r0.x = r1.w;
			break;
		}
		r2 = (r1.w >= r1.x) ? -1 : 0;
		if (r2.x != 0) {
			r1.y = -1082130432;
			r0.x = r1.w;
			break;
		} else {
			r1.y = r1.z;
		}
		r0.x = r1.w;
	}
	o.x = asfloat(r1.y);
	o.y = (float)r0.x;
	o.zw = float2(0, 1);

	return o;
}
