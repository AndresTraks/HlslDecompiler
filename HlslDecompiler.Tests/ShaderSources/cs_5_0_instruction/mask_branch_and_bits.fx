float bias;

static const float4 icb[5] =
{
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(4, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
};

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int3 r2;
	r0.y = 0;
	r1.zw = int2(0, 0);
	r2 = int3(1102315520, 0, 0);
	while (true) {
		r0.z = ((uint)r2.z >= 5) ? -1 : 0;
		if (r0.z != 0) break;
		r0.x = r2.z;
		r1.xy = r0.xy + sv_dispatchthreadid.xy;
		r0.x = asint(heights.Load(r1.xyz).x);
		r0.x = asint(asfloat(r0.x) + -(bias));
		r0.z = (asfloat(r2.x) < abs(asfloat(r0.x))) ? -1 : 0;
		r0.w = (icb[r2.z].x < asfloat(r2.x)) ? -1 : 0;
		r0.z = r0.w & r0.z;
		if (r0.z != 0) {
			r0.z = (0 < asfloat(r0.x)) ? -1 : 0;
			r0.x = (asfloat(r0.x) < 0) ? -1 : 0;
			r0.x = -(r0.z) + r0.x;
			r0.x = asint((float)r0.x);
			r2.y = (asfloat(r0.x) == bias) ? -1 : 0;
			r2.x = asint(icb[r2.z].x);
		}
		r2.z = r2.z + 1;
	}
	r0.x = asint(asfloat(r2.x) * 0.5);
	r0.x = r2.y & r0.x;
	results[sv_dispatchthreadid.x] = asfloat(r0.x);
}
