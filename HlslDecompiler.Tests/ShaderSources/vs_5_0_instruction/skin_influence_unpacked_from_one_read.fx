cbuffer Cam : register(b0)
{
	float4x4 viewProj;
};

StructuredBuffer<float4x3> bones : register(t0);
StructuredBuffer<uint> influences : register(t1);

struct VS_IN
{
	float3 position : POSITION;
	uint blendindices : BLENDINDICES;
	uint blendcount : BLENDCOUNT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 o;

	float4 r0;
	float4 r1;
	int3 r2;
	float4 r3;
	float4 r4;
	float4 r5;
	r0.xyz = i.position.xyz;
	r0.w = 1;
	r1.xyz = float3(0, 0, 0);
	r2.x = 0;
	while (true) {
		r2.y = ((uint)r2.x >= i.blendcount) ? -1 : 0;
		if (r2.y != 0) break;
		r2.y = r2.x + i.blendindices;
		r2.y = influences[r2.y];
		r2.z = (uint)r2.y >> 16;
		r2.z = asint((float)(uint)r2.z);
		r2.z = asint(asfloat(r2.z) * 0.0000152590219);
		r2.y = r2.y & 65535;
		r3 = transpose(bones[r2.y])[0];
		r4 = transpose(bones[r2.y])[1];
		r5 = transpose(bones[r2.y])[2];
		r3.x = dot(r0, r3);
		r3.y = dot(r0, r4);
		r3.z = dot(r0, r5);
		r1.xyz = r3.xyz * asfloat(r2.zzz) + r1.xyz;
		r2.x = r2.x + 1;
	}
	r1.w = 1;
	o.x = dot(r1, transpose(viewProj)[0]);
	o.y = dot(r1, transpose(viewProj)[1]);
	o.z = dot(r1, transpose(viewProj)[2]);
	o.w = dot(r1, transpose(viewProj)[3]);

	return o;
}
