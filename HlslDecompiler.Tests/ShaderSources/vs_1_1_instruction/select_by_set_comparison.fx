float4x4 wvp;
float time;
float4 wave;

struct VS_IN
{
	float4 position : POSITION;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 color : COLOR;
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 r0;
	float4 r1;
	float2 r2;
	r0.x = wave.x;
	r0.x = i.position.x * r0.x + time.x;
	r1.y = frac(r0.x);
	r0.x = -r1.y + 1;
	r0.y = -r0.x + r1.y;
	r0.z = (r1.y < 0.5) ? 1 : 0;
	r0.x = r0.z * r0.y + r0.x;
	r1.y = r0.x * wave.y + i.position.y;
	r1.xzw = i.position.xzw;
	o.position.x = dot(r1, transpose(wvp)[0]);
	o.position.y = dot(r1, transpose(wvp)[1]);
	o.position.z = dot(r1, transpose(wvp)[2]);
	o.position.w = dot(r1, transpose(wvp)[3]);
	o.color.z = (r1.y >= wave.w) ? 1 : 0;
	r0.z = 0.1;
	r0.y = r0.z * time.x;
	r2.y = frac(r0.y);
	r1.x = r2.y;
	r1.y = 0;
	o.texcoord = r1.xy + i.texcoord.xy;
	o.color.x = exp2(r0.x);
	o.color.w = max(r0.x, 0.25);
	o.color.y = log2(wave.z);

	return o;
}
