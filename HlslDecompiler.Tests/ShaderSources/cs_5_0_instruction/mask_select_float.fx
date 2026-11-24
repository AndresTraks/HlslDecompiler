float bias;

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int2 r2;
	r0.y = 0;
	r1.zw = int2(0, 0);
	r0.xzw = int3(1, 1102315520, 0);
	while (true) {
		r2.x = ((uint)r0.x >= 6) ? -1 : 0;
		if (r2.x != 0) break;
		r1.xy = r0.xy + sv_dispatchthreadid.xy;
		r1.x = asint(heights.Load(r1.xyz).x);
		r1.x = asint(asfloat(r1.x) + -(bias));
		r2.x = asint(abs(asfloat(r1.x)));
		r1.y = (asfloat(r0.z) < asfloat(r2.x)) ? -1 : 0;
		r2.y = (0 < asfloat(r1.x)) ? -1 : 0;
		r0.zw = (r1.yy != 0) ? r2.xy : r0.zw;
		r0.x = r0.x + 1;
	}
	r0.x = asint(asfloat(r0.z) * 0.5);
	r0.x = r0.w & r0.x;
	results[sv_dispatchthreadid.x] = asfloat(r0.x);
}
