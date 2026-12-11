export interface Point {
  latitude: number;
  longitude: number;
}

export interface Province extends Point {
  id: string;
  name: string;
}

export type Geolocator = Pick<Geolocation, 'getCurrentPosition'>;

const TIMEOUT_MS = 10_000;
const PERMISSION_DENIED = 1;
const EARTH_RADIUS_KM = 6371;

/** De Arrecife a Las Palmas, la mayor distancia a una capital, hay unos 205 km. */
const MAX_DISTANCE_KM = 220;

/** Provincia con la capital más cercana, o `null` si el punto queda lejos de todas. */
export function findProvince(point: Point, provinces: readonly Province[]): Province | null {
  let nearest: Province | null = null;
  let shortest = MAX_DISTANCE_KM;
  for (const province of provinces) {
    const distance = distanceKm(point, province);
    if (distance <= shortest) {
      nearest = province;
      shortest = distance;
    }
  }
  return nearest;
}

/**
 * Pide la posición al navegador, con poca precisión. El límite propio cubre a quien no contesta al
 * aviso de permiso: el del navegador solo cuenta desde que se concede.
 */
export function locate(geolocator: Geolocator): Promise<Point | 'denied' | 'unavailable'> {
  return new Promise(resolve => {
    setTimeout(() => resolve('unavailable'), TIMEOUT_MS);
    geolocator.getCurrentPosition(
      ({ coords }) => resolve({ latitude: coords.latitude, longitude: coords.longitude }),
      error => resolve(error.code === PERMISSION_DENIED ? 'denied' : 'unavailable'),
      { enableHighAccuracy: false, timeout: TIMEOUT_MS, maximumAge: 600_000 }
    );
  });
}

function distanceKm(a: Point, b: Point): number {
  const radians = (degrees: number) => (degrees * Math.PI) / 180;
  const latitude = radians(b.latitude - a.latitude);
  const longitude = radians(b.longitude - a.longitude);
  const h =
    Math.sin(latitude / 2) ** 2 +
    Math.cos(radians(a.latitude)) * Math.cos(radians(b.latitude)) * Math.sin(longitude / 2) ** 2;
  return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(h));
}
