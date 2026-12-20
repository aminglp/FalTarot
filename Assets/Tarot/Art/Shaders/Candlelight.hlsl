#ifndef TAROT_CANDLELIGHT
#define TAROT_CANDLELIGHT

// Positions are wick coordinates in the source illustration, measured from its top left.
// Remove the painted hot spot, then draw a tapered flame with a moving tip and a steady base.
void Candle(inout float3 rgb, float2 pixel, float3 wick, float seed)
{
    float2 q = (pixel - wick.xy) * float2(1,-1) / wick.z;
    [branch] if (abs(q.x) > 2.45 || abs(q.y-.35) > 2.65) return;
    float t = _FireTime + seed;
    float gust = sin(3.1*t + sin(1.7*t)) + .36*sin(7.7*t+seed) + .21*sin(14.1*t);
    float intensity = .78 + .13*sin(6.7*t) + .065*sin(17.3*t) + .08*gust;
    float2 halo = q-float2(.045*gust,.34);
    float weight = exp(-1.32*dot(halo,halo));
    rgb *= 1 + .27*(intensity-.7)*exp(-.65*dot(halo,halo));
    rgb += float3(.49,.115,.013) * intensity * weight;
    [branch] if (q.y < -.06 || q.y > 1.48 || abs(q.x) > .67) return;
    float old = (1-smoothstep(.082,.222,abs(q.x))) * smoothstep(-.04,.12,q.y) *
                (1-smoothstep(.90,1.18,q.y));
    rgb = lerp(rgb, float3(.48,.087,.013)*weight, old*.93);
    float h = q.y / (1.01 + .092*gust + .055*sin(9.4*t));
    float v = saturate(h);
    float x = q.x - _FlameSway*v*v*(gust+.42*sin(t*6-v*5));
    float width = .20*sqrt(saturate(v*6.5)) * (1.-v) * (.93+.085*sin(t*10-v*6));
    float d = max(abs(x)-width,max(-h,h-1));
    float rim = 1-smoothstep(-.016,.031,d);
    float core = 1-smoothstep(-.009,.033,max(abs(x)-width*.57,max(.04-h,h-.62)));
    rgb += float3(1,.31,.035)*exp(-10*max(0,d))*intensity*.78;
    rgb = lerp(rgb, lerp(float3(1.85,.99,.32),float3(1.6,.38,.035),v),rim);
    rgb = lerp(rgb,float3(2.1,1.88,1.24),core);
    rgb += float3(.08,.15,.46)*exp(-150*dot(q,q));
}
void TableLights(inout float3 color, float2 pixel)
{
    if (_Mobile > .5)
    {
        Candle(color,pixel,float3(91,38,29),.3);
        Candle(color,pixel,float3(825,63,24),2.7);
        Candle(color,pixel,float3(855,41,28),5.4);
    }
    else
    {
        Candle(color,pixel,float3(71,683,49),.5);
        Candle(color,pixel,float3(131,766,39),2.2);
        Candle(color,pixel,float3(1570,99,33),5.7);
        Candle(color,pixel,float3(1608,70,37),.1);
    }
}
#endif
