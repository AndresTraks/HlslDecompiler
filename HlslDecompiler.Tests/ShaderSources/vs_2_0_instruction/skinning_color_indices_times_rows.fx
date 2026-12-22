float4x4 wvp : register(c0);
float4 bones[72] : register(c4);

struct VS_IN
{
	float4 position : POSITION;
	float4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	int2 a0;
	float3 r1;
	r0.xy = i.blendindices.zy * 765.00586;
	a0 = r0.yx;
	r0.x = dot(bones[a0.x], i.position);
	r0.y = dot(bones[a0.x + 1], i.position);
	r0.z = dot(bones[a0.x + 2], i.position);
	r0.xyz = r0.xyz * i.blendweight.yyy;
	r1.x = dot(bones[a0.y], i.position);
	r1.y = dot(bones[a0.y + 1], i.position);
	r1.z = dot(bones[a0.y + 2], i.position);
	r0.xyz = r1.xyz * i.blendweight.xxx + r0.xyz;
	r0.w = 1;
	o.position.x = dot(r0, transpose(wvp)[0]);
	o.position.y = dot(r0, transpose(wvp)[1]);
	o.position.z = dot(r0, transpose(wvp)[2]);
	o.position.w = dot(r0, transpose(wvp)[3]);
	o.texcoord = i.texcoord.xy;

	return o;
}
