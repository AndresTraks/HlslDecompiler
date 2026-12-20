float4 levels;

Texture2D source;
RWStructuredBuffer<uint> histogram : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	histogram[sv_dispatchthreadid.x] = min((uint)(dot(source.Load(uint3(sv_dispatchthreadid.xy, 0)).xyz, levels.xyz) * levels.w), 15);
}
