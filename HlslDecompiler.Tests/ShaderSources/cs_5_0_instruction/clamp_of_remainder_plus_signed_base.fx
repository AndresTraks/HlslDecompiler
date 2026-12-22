cbuffer C : register(b0)
{
	int origin;
	uint width;
};

Texture2D src;
RWStructuredBuffer<float4> dst : register(u0);

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	int4 r0;
	int r1;
	r0.x = (uint)i.sv_groupthreadid.x % 18;
	r0.x = r0.x + origin;
	r0.x = max(r0.x, 0);
	r0.y = (int)width + -1;
	r0.x = min(r0.y, r0.x);
	r0.yzw = int3(0, 0, 0);
	r0 = asint(src.Load(r0.xyz));
	r1 = i.sv_groupid.x * 64 + i.sv_groupthreadid.x;
	dst[r1.x] = asfloat(r0);
}
