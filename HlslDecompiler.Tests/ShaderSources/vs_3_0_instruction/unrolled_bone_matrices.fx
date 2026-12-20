float4x4 wvp : register(c0);
float4x4 bones[4] : register(c4);

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : POSITION
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.x = dot(i.position, transpose(bones[1])[0]);
	r0.y = dot(i.position, transpose(bones[1])[1]);
	r0.z = dot(i.position, transpose(bones[1])[2]);
	r0.w = dot(i.position, transpose(bones[1])[3]);
	r0 = r0 * i.blendweight.y;
	r1.x = dot(i.position, transpose(bones[0])[0]);
	r1.y = dot(i.position, transpose(bones[0])[1]);
	r1.z = dot(i.position, transpose(bones[0])[2]);
	r1.w = dot(i.position, transpose(bones[0])[3]);
	r0 = r1 * i.blendweight.x + r0;
	r1.x = dot(i.position, transpose(bones[2])[0]);
	r1.y = dot(i.position, transpose(bones[2])[1]);
	r1.z = dot(i.position, transpose(bones[2])[2]);
	r1.w = dot(i.position, transpose(bones[2])[3]);
	r0 = r1 * i.blendweight.z + r0;
	r1.x = dot(i.position, transpose(bones[3])[0]);
	r1.y = dot(i.position, transpose(bones[3])[1]);
	r1.z = dot(i.position, transpose(bones[3])[2]);
	r1.w = dot(i.position, transpose(bones[3])[3]);
	r0 = r1 * i.blendweight.w + r0;
	o.x = dot(r0, transpose(wvp)[0]);
	o.y = dot(r0, transpose(wvp)[1]);
	o.z = dot(r0, transpose(wvp)[2]);
	o.w = dot(r0, transpose(wvp)[3]);

	return o;
}
