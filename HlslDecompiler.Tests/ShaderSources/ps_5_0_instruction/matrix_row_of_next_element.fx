cbuffer C : register(b0)
{
	float4x4 m[4];
	float split;
};

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	int r0;
	r0 = (texcoord.w < split) ? -1 : 0;
	r0 = (r0.x != 0) ? 0 : 4;
	o.x = dot(texcoord, transpose(m[r0.x / 4])[2]);
	o.y = dot(texcoord, transpose(m[r0.x / 4 + 1])[2]);
	o.zw = float2(0, 1);

	return o;
}
