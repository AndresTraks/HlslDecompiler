float4 offset;
float4 velocity;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = -texcoord.x >= 0 ? tex2D(s, texcoord).w : 1;
	float3 t1 = -texcoord.x >= 0 ? tex2D(s, texcoord).zyx : tex2D(s, texcoord.yx).zyx;
	float t2 = t0;
	[branch]
	if (t2 >= 0) {
		t0 = t1.y + velocity.x >= 0 ? t1.y + velocity.x : 1 + velocity.x + t1.y;
		t1.xy = t1.zx + velocity.yz >= 0 ? t1.zx + velocity.yz : 1 + velocity.yz + t1.zx;
		t1.z = t1.x - offset.y >= 0 ? t1.x - offset.y : t1.x + 1 - offset.y;
	} else {
		if (t2 < 0) {
			t0 = 0;
			t1 = 0;
		}
	}
	return float4(t0, t1);
}
