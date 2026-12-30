cbuffer cb : register(b0)
{
	uint lightCount;
	uint tilesX;
	float4 tilePlanes[4];
};

StructuredBuffer<float4> lightSpheres : register(t0);
RWStructuredBuffer<uint> tileLights : register(u0);

groupshared uint g0;
groupshared uint g1[32];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	if (i.sv_groupindex == 0) {
		g0 = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	for (uint j = i.sv_groupindex; j < lightCount; j += 64) {
		float4 t1 = lightSpheres[j];
		if (-t1.w < dot(tilePlanes[0], float4(t1.xyz, 1)) && -t1.w < dot(tilePlanes[1], float4(t1.xyz, 1)) && -t1.w < dot(tilePlanes[2], float4(t1.xyz, 1)) && -t1.w < dot(tilePlanes[3], float4(t1.xyz, 1))) {
			uint t2;
			InterlockedAdd(g0, 1, t2);
			if (t2 < 32) {
				g1[t2] = j;
			}
		}
	}
	GroupMemoryBarrierWithGroupSync();
	uint t3 = i.sv_groupid.y * tilesX + i.sv_groupid.x;
	uint t4 = g0;
	uint t5 = min(t4, 32);
	if (i.sv_groupindex == 0) {
		tileLights[33 * t3] = t5;
	}
	if (i.sv_groupindex < t5) {
		tileLights[33 * t3 + i.sv_groupindex + 1] = g1[i.sv_groupindex];
	}
}
