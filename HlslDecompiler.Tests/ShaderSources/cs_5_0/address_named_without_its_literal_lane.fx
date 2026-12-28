Texture2D src;
RWTexture2D<float4> dst : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint2 t0;
	src.GetDimensions(t0.x, t0.y);
	if (any(sv_dispatchthreadid.xy >= (t0 >> 1))) return;
	uint2 t1 = 2 * sv_dispatchthreadid.xy;
	dst[sv_dispatchthreadid.xy] = 0.25 * (src.Load(int3(sv_dispatchthreadid.xy * 2, 0)) + src.Load(int3(t1, 0) + int3(1, 0, 0)) + src.Load(int3(t1, 0) + int3(0, 1, 0)) + src.Load(int3(t1, 0) + int3(1, 1, 0)));
}
