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
	int3 r0;
	int4 r1;
	if (i.sv_groupindex.x == 0) {
		g0 = 0;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = i.sv_groupindex.x;
	while (true) {
		r0.y = ((uint)r0.x >= lightCount) ? -1 : 0;
		if (r0.y != 0) break;
		r1 = asint(lightSpheres[r0.x]);
		r0.y = asint(dot(tilePlanes[0].xyz, asfloat(r1.xyz)));
		r0.y = asint(asfloat(r0.y) + tilePlanes[0].w);
		r0.z = asint(dot(tilePlanes[1].xyz, asfloat(r1.xyz)));
		r0.z = asint(asfloat(r0.z) + tilePlanes[1].w);
		r0.yz = (-(asfloat(r1.ww)) < asfloat(r0.yz)) ? -1 : 0;
		r0.y = r0.z & r0.y;
		r0.z = asint(dot(tilePlanes[2].xyz, asfloat(r1.xyz)));
		r0.z = asint(asfloat(r0.z) + tilePlanes[2].w);
		r0.z = (-(asfloat(r1.w)) < asfloat(r0.z)) ? -1 : 0;
		r0.y = r0.z & r0.y;
		r0.z = asint(dot(tilePlanes[3].xyz, asfloat(r1.xyz)));
		r0.z = asint(asfloat(r0.z) + tilePlanes[3].w);
		r0.z = (-(asfloat(r1.w)) < asfloat(r0.z)) ? -1 : 0;
		r0.y = r0.z & r0.y;
		if (r0.y != 0) {
			InterlockedAdd(g0, 1, r1.x);
			r0.y = ((uint)r1.x < 32) ? -1 : 0;
			if (r0.y != 0) {
				g1[r1.x] = r0.x;
			}
		}
		r0.x = r0.x + 64;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = i.sv_groupid.y * tilesX + i.sv_groupid.x;
	r0.y = g0;
	r0.y = min((uint)r0.y, 32);
	if (i.sv_groupindex.x == 0) {
		r0.z = r0.x * 33;
		tileLights[r0.z] = r0.y;
	}
	r0.y = (i.sv_groupindex.x < (uint)r0.y) ? -1 : 0;
	if (r0.y != 0) {
		r0.x = r0.x * 33 + i.sv_groupindex.x;
		r0.x = r0.x + 1;
		r0.y = g1[i.sv_groupindex.x];
		tileLights[r0.x] = r0.y;
	}
}
