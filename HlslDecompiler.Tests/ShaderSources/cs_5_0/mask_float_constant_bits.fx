float bias;

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = heights.Load(int3(sv_dispatchthreadid.xy, 0)).x - bias;
	int t1 = t0 < 1 ? (t0 == 0 ? -1 : 0) : 1056964608;
	results[sv_dispatchthreadid.x] = asfloat(t1) + asfloat(t1 & asint(0.25 * t0));
}
