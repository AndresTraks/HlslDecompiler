float threshold;

Texture2D<float> heights;
RWStructuredBuffer<uint> packed : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = heights.Load(int3(sv_dispatchthreadid.xy, 0)).x;
	int t1 = (abs(t0 - heights.Load(int3(sv_dispatchthreadid.xy, 0) + int3(1, 0, 0)).x) >= abs(t0 - heights.Load(int3(sv_dispatchthreadid.xy, 0) + int3(0, 1, 0)).x) ? -1 : 0);
	packed[sv_dispatchthreadid.x] = ((sv_dispatchthreadid.y * 256) & ~1) | (t1 & 1);
	if (threshold < t0) {
		packed[sv_dispatchthreadid.x + 64] = sv_dispatchthreadid.x | (t1 ? 2 : 0);
	}
}
