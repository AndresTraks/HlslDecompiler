float4x4 wvp;
float weights[4];
float texWidth;
sampler2D morphTex : register(s0);

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.x = 0.5 + i.texcoord.x;
	r0.y = 1 / texWidth.x;
	r0.x = r0.y * r0.x;
	r0.zw = 0;
	r1.xyz = i.position.xyz;
	r2.x = 0;
	[loop]
	for (int i0 = 0; i0 < 4; i0++) {
		r2.xy = r2.xx + float2(1, 0.5);
		r0.y = r2.y * 0.25;
		r3 = tex2Dlod(morphTex, r0);
		r2.yzw = r3.xyz * weights[i0].xxx;
		r1.xyz = r1.xyz + r2.yzw;
	}
	r1.w = 1;
	o.position.x = dot(r1, transpose(wvp)[0]);
	o.position.y = dot(r1, transpose(wvp)[1]);
	o.position.z = dot(r1, transpose(wvp)[2]);
	o.position.w = dot(r1, transpose(wvp)[3]);
	o.texcoord = i.normal.xyz;

	return o;
}
